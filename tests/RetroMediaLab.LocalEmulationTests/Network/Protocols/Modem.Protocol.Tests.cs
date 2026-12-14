using System.Buffers.Binary;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using RetroMediaLab.Chips.Network.Rockwell.R6785;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.LocalEmulationTests.Network.Protocols;
public sealed class ModemProtocolTests
{
    private static byte[] Capture(Action<BinaryWriter> capture)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        capture(writer);
        return stream.ToArray();
    }

    private static void Restore(byte[] context, Action<BinaryReader> restore)
    {
        using var stream = new MemoryStream(context);
        using var reader = new BinaryReader(stream);
        restore(reader);
        Assert.Equal(stream.Length, stream.Position);
    }

    private static byte[] Drain(IModemInStream stream)
    {
        var result = new List<byte>();
        while (stream.Available() > 0)
            result.Add((byte)stream.Read());
        return result.ToArray();
    }

    [Fact]
    public void HdlcCrcMatchesIndependentBitwiseOracle()
    {
        byte[] bytes = Encoding.ASCII.GetBytes("123456789");
        Assert.Equal(0x906e, HdlcCrcFunctions.Calculate(bytes));
        for (int length = 1; length <= 512; length++)
        {
            bytes = Enumerable.Range(0, length).Select(i => (byte)(i * 37)).ToArray();
            ushort crc = 0xffff;
            foreach (byte value in bytes)
            {
                crc ^= value;
                for (int bit = 0; bit < 8; bit++)
                    crc = (ushort)((crc >> 1) ^ ((crc & 1) != 0 ? 0x8408 : 0));
            }

            Assert.Equal((ushort)~crc, HdlcCrcFunctions.Calculate(bytes));
        }
    }

    [Fact]
    public void V14RoundTripsEveryByteAcrossPartialFrameContext()
    {
        byte[] bytes = Enumerable.Range(0, 256).Select(i => (byte)i).ToArray();
        var encoder = new V14Encoder();
        foreach (byte value in bytes)
            encoder.Write(value);
        encoder.Flush();
        byte[] encoded = Drain(encoder);
        var decoder = new V14Decoder();
        foreach (byte value in encoded.Take(13))
            decoder.Write(value);
        var restored = new V14Decoder();
        Restore(Capture(decoder.CaptureContext), restored.RestoreContext);
        foreach (byte value in encoded.Skip(13))
        {
            decoder.Write(value);
            restored.Write(value);
        }

        Assert.Equal(bytes, Drain(decoder));
        Assert.Equal(bytes, Drain(restored));
    }

    [Fact]
    public void HdlcPreservesStuffingAndQueuedFramesAcrossContext()
    {
        byte[] bytes = Enumerable.Range(0, 256).Select(i => (byte)i).Concat(Enumerable.Repeat((byte)0xff, 40)).ToArray();
        var encoder = new HdlcEncoder();
        encoder.SendFrame(bytes);
        encoder.SendFlag();
        encoder.SendFlag();
        byte[] encoded = Drain(encoder);
        var decoder = new HdlcDecoder();
        foreach (byte value in encoded.Take(29))
            decoder.Write(value);
        var restored = new HdlcDecoder();
        Restore(Capture(decoder.CaptureContext), restored.RestoreContext);
        foreach (byte value in encoded.Skip(29))
        {
            decoder.Write(value);
            restored.Write(value);
        }

        Assert.Equal(bytes, decoder.GetFrame());
        Assert.Equal(bytes, restored.GetFrame());
        encoder.SendFrame(bytes);
        encoder.SendFlag();
        encoder.SendFlag();
        foreach (byte value in Drain(encoder))
            decoder.Write(value);
        Restore(Capture(decoder.CaptureContext), restored.RestoreContext);
        Assert.True(restored.FrameAvailable());
        Assert.Equal(bytes, restored.GetFrame());
    }

    [Fact]
    public void HdlcRejectsShortFramesWithoutIndexingOutsideTheirPayload()
    {
        var decoder = new HdlcDecoder();
        foreach (byte value in new byte[]
        {
            0x7e,
            0,
            0x7e,
            0x7e
        }

        )
            decoder.Write(value);
        Assert.False(decoder.FrameAvailable());
    }

    private static byte[] Payload(int kind) => kind switch
    {
        0 => Enumerable.Range(0, 4096).Select(i => (byte)(i * 37 + i / 31)).ToArray(),
        1 => Enumerable.Repeat((byte)0, 4096).ToArray(),
        _ => Encoding.ASCII.GetBytes(string.Concat(Enumerable.Repeat("Retro Media Lab modem context. ", 160)))};
    private static byte[] Compress(byte[] input)
    {
        var compressor = new V42BisCompressor();
        foreach (byte value in input)
            compressor.Write(value);
        compressor.Flush();
        return Drain(compressor);
    }

    [Fact]
    public void CompressionMatchesPreExtractionOracle()
    {
        var hashes = new List<string>();
        for (int kind = 0; kind < 3; kind++)
        {
            byte[] input = Payload(kind);
            byte[] compressed = Compress(input);
            hashes.Add(Convert.ToHexString(SHA256.HashData(compressed)));
            var decompressor = new V42BisDecompressor();
            foreach (byte value in compressed)
                decompressor.Write(value);
            Assert.Equal(input, Drain(decompressor));
        }

        Assert.Equal(new[] { "A845BD605638188C6803F1C62FB54C0371D71167B8038FA21EEE111D3E691B63", "81542C899C9F16B59A4FD1202627A7813C8454670FA84C6EAEB407D939B4FC98", "8221FDBEA8F49FAD702C3516028A8A599BCE6489E742CA5113FC82808398F59C" }, hashes);
    }

    [Fact]
    public void V42BisDictionaryAndPendingBitsSurviveContext()
    {
        byte[] bytes = Payload(0);
        var compressor = new V42BisCompressor();
        foreach (byte value in bytes.Take(1301))
            compressor.Write(value);
        var restored = new V42BisCompressor();
        Restore(Capture(compressor.CaptureContext), restored.RestoreContext);
        foreach (byte value in bytes.Skip(1301))
        {
            compressor.Write(value);
            restored.Write(value);
        }

        compressor.Flush();
        restored.Flush();
        byte[] encoded = Drain(compressor);
        Assert.Equal(encoded, Drain(restored));
        var decoder = new V42BisDecompressor();
        foreach (byte value in encoded.Take(67))
            decoder.Write(value);
        var other = new V42BisDecompressor();
        Restore(Capture(decoder.CaptureContext), other.RestoreContext);
        foreach (byte value in encoded.Skip(67))
        {
            decoder.Write(value);
            other.Write(value);
        }

        Assert.Equal(bytes, Drain(decoder));
        Assert.Equal(bytes, Drain(other));
    }

    private sealed class Input(IEnumerable<byte> values) : IModemInStream
    {
        public Queue<byte> Values { get; } = new(values);

        public int Read() => Values.TryDequeue(out byte value) ? value : -1;
        public int Available() => Values.Count;
    }

    private sealed class Output : IModemOutStream
    {
        public List<byte> Values { get; } = [];

        public void Write(byte value) => Values.Add(value);
    }

    [Fact]
    public void V42NegotiationFramesAndUnacknowledgedDataSurviveContext()
    {
        ulong now = 1;
        var input = new Input(Payload(0));
        var output = new Output();
        var protocol = new V42Protocol(input, output, () => now);
        protocol.Reset();
        var preamble = new V14Encoder();
        preamble.SetStopBits(9);
        foreach (byte value in new byte[]
        {
            0x11,
            0x91,
            0x11,
            0x91
        }

        )
            preamble.Write(value);
        preamble.SetStopBits(1);
        preamble.Write(0x7e);
        preamble.Flush();
        foreach (byte value in Drain(preamble))
            protocol.Write(value);
        var encoder = new HdlcEncoder();
        encoder.SendFrame(new byte[] { 3, 0x6f });
        encoder.SendFlag();
        encoder.SendFlag();
        foreach (byte value in Drain(encoder))
            protocol.Write(value);
        for (int i = 0; i < 17; i++)
            protocol.Read();
        byte[] snapshot = Capture(protocol.CaptureContext);
        Assert.Equal(3, BinaryPrimitives.ReadInt32LittleEndian(snapshot.AsSpan(4)));
        var otherInput = new Input(input.Values.ToArray());
        var otherOutput = new Output();
        var other = new V42Protocol(otherInput, otherOutput, () => now);
        Restore(snapshot, other.RestoreContext);
        Assert.Equal(snapshot, Capture(other.CaptureContext));
        for (int i = 0; i < 1024; i++)
            Assert.Equal(protocol.Read(), other.Read());
        now += 1_000_000_001;
        for (int i = 0; i < 1024; i++)
            Assert.Equal(protocol.Read(), other.Read());
        Assert.Equal(Capture(protocol.CaptureContext), Capture(other.CaptureContext));
    }

    [Fact]
    public void V8BisUsesEmulatedNanosecondsAndRestoresToneAndFrameState()
    {
        ulong now = 1;
        var protocol = new V8BisProtocol(() => now);
        Assert.Equal(0, protocol.DetectTone());
        now += 399_999_999;
        Assert.Equal(0, protocol.DetectTone());
        now++;
        Assert.Equal(0, protocol.DetectTone());
        Assert.Equal(0xe0, protocol.DetectTone());
        var other = new V8BisProtocol(() => now);
        Restore(Capture(protocol.CaptureContext), other.RestoreContext);
        now += 100_000_000;
        Assert.Equal(0xe0, protocol.DetectTone());
        Assert.Equal(0xe0, other.DetectTone());
        Assert.Equal(0x20, protocol.DetectTone());
        Assert.Equal(0x20, other.DetectTone());
        protocol.EmitTone(0x33);
        Restore(Capture(protocol.CaptureContext), other.RestoreContext);
        Assert.Equal(Drain(protocol), Drain(other));
    }
}
