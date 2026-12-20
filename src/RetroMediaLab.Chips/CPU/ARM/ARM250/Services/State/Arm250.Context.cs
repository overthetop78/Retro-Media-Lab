using System.IO;
using System.Security.Cryptography;
using Arm250Constants = RetroMediaLab.Chips.CPU.ARM.ARM250.Constants.Arm250Constants;

namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Services;

public sealed partial class Arm250
{
    public byte[] SaveContext()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(0xa2500001u); writer.Write(SHA256.HashData(_rom.Span));
        writer.Write(_videoControl); writer.Write(_videoPhase); writer.Write(_videoClockHz);
        foreach (byte[] part in new[] { _cpu.SaveContext(), _memory.SaveContext(), _ioc.SaveContext(), _video.SaveContext() })
        {
            writer.Write(part.Length); writer.Write(part);
        }
        return stream.ToArray();
    }

    public bool CanLoadContext(ReadOnlySpan<byte> state) => ParseContext(state) is not null;

    public void LoadContext(ReadOnlySpan<byte> state)
    {
        var parsed = ParseContext(state) ?? throw new ArgumentException("Invalid ARM250 context.", nameof(state));
        // Every owner was validated before the first mutation. Child loads are silent.
        _memory.LoadContext(parsed.Memory); _ioc.LoadContext(parsed.Ioc);
        _video.LoadContext(parsed.Video); _cpu.LoadContext(parsed.Cpu);
        _videoControl = parsed.Control; _videoPhase = parsed.Phase; _videoClockHz = parsed.Clock;
    }

    private sealed record Context(byte Control, long Phase, int Clock, byte[] Cpu, byte[] Memory, byte[] Ioc, byte[] Video);

    private Context? ParseContext(ReadOnlySpan<byte> state)
    {
        if (state.Length < 4 + SHA256.HashSizeInBytes + 1 + 8 + 4 + 16) return null;
        try
        {
            using var stream = new MemoryStream(state.ToArray(), writable: false);
            using var reader = new BinaryReader(stream);
            if (reader.ReadUInt32() != 0xa2500001u
                || !reader.ReadBytes(SHA256.HashSizeInBytes).AsSpan().SequenceEqual(SHA256.HashData(_rom.Span))) return null;
            byte control = reader.ReadByte(); long phase = reader.ReadInt64(); int clock = reader.ReadInt32();
            if (phase < 0 || phase >= Arm250Constants.ReferenceClockHz
                || clock is not (Arm250Constants.ReferenceClockHz or Arm250Constants.VgaClockHz or Arm250Constants.HighVideoClockHz)) return null;
            int selected = (control >> 2) & 3;
            if (selected < 3 && clock != (selected == 0 ? Arm250Constants.ReferenceClockHz : selected == 1 ? Arm250Constants.VgaClockHz : Arm250Constants.HighVideoClockHz)) return null;
            byte[] cpu = ReadContextPart(reader), memory = ReadContextPart(reader), ioc = ReadContextPart(reader), video = ReadContextPart(reader);
            if (stream.Position != stream.Length || !_cpu.CanLoadContext(cpu) || !_memory.CanLoadContext(memory)
                || !_ioc.CanLoadContext(ioc) || !_video.CanLoadContext(video)) return null;
            return new(control, phase, clock, cpu, memory, ioc, video);
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException) { return null; }
    }

    private static byte[] ReadContextPart(BinaryReader reader)
    {
        int size = reader.ReadInt32();
        if (size < 0 || size > reader.BaseStream.Length - reader.BaseStream.Position)
            throw new InvalidDataException("Invalid ARM250 child context.");
        return reader.ReadBytes(size);
    }
}
