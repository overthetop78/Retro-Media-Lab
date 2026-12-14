using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Xunit.Abstractions;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;

namespace RetroMediaLab.Tests.Emulation.Sega.SegaEmu.Hardware.Maple;

[Collection("Dreamcast boot")]
public sealed unsafe partial class MapleFrameTests : IDisposable
{
    private readonly Func<(bool Slave, int DrivingSimSlave)>? _previousArcadeSettings = MapleSettings.ReadArcadeSettings;
    private readonly byte[]? _previousEeprom = MapleDevices.Eeprom;

    public MapleFrameTests(ITestOutputHelper output)
    {
        _output = output;
        MapleSettings.ReadArcadeSettings = static () => (true, 0);
    }

    public void Dispose()
    {
        MapleSettings.ReadArcadeSettings = _previousArcadeSettings;
        MapleDevices.Eeprom = _previousEeprom;
    }

    [Fact]
    public void MessageKeepsItsBinaryLayoutAndMaximumPayload()
    {
        Assert.Equal(1024, sizeof(MapleMessage));
        Assert.Equal(4, Marshal.OffsetOf<MapleMessage>(nameof(MapleMessage.Data)).ToInt32());
        MapleMessage message = default;
        message.PushData(new byte[1020]);
        Assert.Equal(255, message.Size);
        Assert.Equal(1020u, message.GetDataSize());
        Assert.Throws<ArgumentOutOfRangeException>(() => message.PushData(new byte[1]));
        Assert.Equal(255, message.Size);
    }

    [Theory]
    [InlineData(1021)]
    [InlineData(1024)]
    public void OversizedPayloadIsRejectedWithoutChangingTheHeader(int length)
    {
        MapleMessage message = default;
        Assert.Throws<ArgumentOutOfRangeException>(() => message.PushData(new byte[length]));
        Assert.Equal(0, message.Size);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void PayloadPaddingIsCleared(int length)
    {
        MapleMessage message = default;
        new Span<byte>(message.Data, 1020).Fill(0xcc);
        message.PushData(new byte[length]);
        Assert.Equal(1, message.Size);
        Assert.All(new ReadOnlySpan<byte>(message.Data + length, 4 - length).ToArray(), value => Assert.Equal(0, value));
        Assert.Equal(0xcc, message.Data[4]);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    [InlineData(int.MaxValue)]
    public void TypedReadRejectsIndicesOutsideTheAdvertisedPayload(int index)
    {
        MapleMessage message = default;
        message.Size = 1;
        Assert.Throws<ArgumentOutOfRangeException>(() => message.ReadData<uint>(index));
    }

    [Fact]
    public void TypedReadUsesTheDeclaredLengthAndAcceptsUnalignedTypes()
    {
        MapleMessage message = default;
        message.PushData(0x44332211u);
        Assert.Equal(0x11, message.ReadData<byte>());
        Assert.Equal(0x4433, message.ReadData<ushort>(1));
        Assert.Equal(0x44332211u, message.ReadData<uint>());
        Assert.Throws<ArgumentOutOfRangeException>(() => message.ReadData<ulong>());
        Assert.Throws<ArgumentException>(() => message.PushData((byte)1));
    }

    [Theory]
    [InlineData(0u)]
    [InlineData(1u)]
    [InlineData(3u)]
    [InlineData(1025u)]
    [InlineData(1028u)]
    public void InvalidDmaLengthDoesNotEnterTheDevice(uint length)
    {
        using var device = new Probe();
        uint* input = stackalloc uint[257];
        uint* output = stackalloc uint[258];
        output[256] = 0xabcdef01;
        Assert.Equal(4u, device.RawDma(input, length, output));
        Assert.Equal(uint.MaxValue, output[0]);
        Assert.False(device.Called);
        Assert.Equal(0xabcdef01u, output[256]);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void PrimitiveOverflowReturnsAFrameErrorAndReleasesPointers(int operation)
    {
        using var device = new Probe { Operation = operation };
        uint* input = stackalloc uint[1];
        uint* output = stackalloc uint[258];
        input[0] = 0x00110001;
        output[256] = 0xabcdef01;
        Assert.Equal(4u, device.RawDma(input, 4, output));
        Assert.Equal(MapleProtocol.MDRE_TransmitAgain | 0x1100u, output[0]);
        Assert.Equal(0xabcdef01u, output[256]);
        Assert.True(device.PointersReleased);
    }

    [Fact]
    public void ShortIncomingFrameHasARealZeroPaddedMessageAndBoundedPayload()
    {
        using var device = new Probe();
        uint* input = stackalloc uint[3];
        uint* output = stackalloc uint[256];
        input[0] = 0x01000001;
        input[1] = 0x11223344;
        input[2] = 0x55667788;
        Assert.Equal(4u, device.RawDma(input, 12, output));
        Assert.Equal(4u, device.AdvertisedLength);
        Assert.Equal(0, device.TailByte);
        Assert.True(device.PointersReleased);
        input[0] = 0x03000001;
        device.Called = false;
        Assert.Equal(4u, device.RawDma(input, 12, output));
        Assert.Equal(MapleProtocol.MDRE_TransmitAgain, output[0]);
        Assert.False(device.Called);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    [InlineData(1024)]
    [InlineData(int.MaxValue)]
    public void ExternalCallbacksCannotPublishInvalidLengths(int length)
    {
        using var raw = new MapleExternalRawPeripheral(MapleDeviceType.None,
            (int player, ReadOnlySpan<uint> request, Span<uint> response) => length);
        using var external = new MapleExternalPeripheral(MapleDeviceType.None,
            (int player, byte command, Span<byte> response, out int size) => { size = length; return 5; }, null);
        using var stateful = new MapleExternalStatefulPeripheral(MapleDeviceType.None, new Stateful(length));
        uint* input = stackalloc uint[1];
        uint* output = stackalloc uint[256];
        input[0] = 1;
        if (length != 1024)
        {
            Assert.Equal(4u, raw.RawDma(input, 4, output));
            Assert.Equal(uint.MaxValue, output[0]);
        }
        foreach (var device in new MapleDevice[] { external, stateful })
        {
            Assert.Equal(4u, device.RawDma(input, 4, output));
            Assert.Equal(MapleProtocol.MDRE_TransmitAgain, output[0]);
        }
    }

    [Fact]
    public void MieIdentityKeepsBothReplyFrames()
    {
        using var device = new MapleMieImpl();
        byte[] response = Transfer(device, MapleProtocol.MDC_JVSGetId, []);
        Assert.Equal(56, response.Length);
        Assert.Equal(0x07200083u, BitConverter.ToUInt32(response));
        Assert.Equal(0x05200083u, BitConverter.ToUInt32(response, 32));
        // The reference sends 28 + 20 identity bytes, not the complete 52-byte source string.
        Assert.Equal("315-6149    COPYRIGHT SEGA ENTERPRISES CO,LTD.  ", System.Text.Encoding.ASCII.GetString(response.AsSpan(4, 28)) + System.Text.Encoding.ASCII.GetString(response.AsSpan(36, 20)));
    }

    [Fact]
    public void FirmwareIsBoundedAndIndependentBetweenDevices()
    {
        using var first = new MapleMieImpl();
        using var second = new MapleMieImpl();
        byte[] payload = new byte[32];
        payload[0] = 0xff;
        payload.AsSpan(4).Fill(0x35);
        Assert.Equal(12, Transfer(first, MapleProtocol.MDC_JVSUploadFirmware, payload).Length);
        var field = typeof(MapleBaseMie).GetField("_firmwareRam", BindingFlags.NonPublic | BindingFlags.Instance)!;
        byte[] firstRam = Assert.IsType<byte[]>(field.GetValue(first));
        Assert.Null(field.GetValue(second));
        payload[4] = 0x71;
        Transfer(second, MapleProtocol.MDC_JVSUploadFirmware, payload);
        byte[] secondRam = Assert.IsType<byte[]>(field.GetValue(second));
        Assert.NotSame(firstRam, secondRam);
        Assert.Equal(0x35, firstRam[0]);
        Assert.Equal(0x71, secondRam[0]);
        AssertError(Transfer(first, MapleProtocol.MDC_JVSUploadFirmware, payload[..28]));
        payload[2] = 0xff; payload[3] = 0xf0;
        AssertError(Transfer(first, MapleProtocol.MDC_JVSUploadFirmware, payload));
        Assert.Equal(0, firstRam[^1]);
    }

    [Theory]
    [InlineData(0x13)]
    [InlineData(0x17)]
    [InlineData(0x19)]
    [InlineData(0x21)]
    [InlineData(0x27)]
    [InlineData(0x35)]
    public void TruncatedJvsCommandsAreRejectedBeforeMutatingBuffers(byte command)
    {
        using var device = new MapleMieImpl();
        byte[] payload = [command, 1, 0xff, 0];
        AssertError(Transfer(device, MapleProtocol.MDC_JVSCommand, payload));
        uint[] pending = (uint[])typeof(MapleMieImpl).GetField("_receiveLength", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(device)!;
        Assert.All(pending, value => Assert.Equal(0u, value));
    }

    [Fact]
    public void InvalidJvsChannelAndOversizedRepeatAreRejected()
    {
        using var device = new MapleMieImpl();
        AssertError(Transfer(device, MapleProtocol.MDC_JVSCommand, [0x15, 32, 0, 0]));
        byte[,] repeat = (byte[,])typeof(MapleMieImpl).GetField("_repeatRequests", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(device)!;
        repeat[0, 0] = 255;
        byte[] payload = new byte[12];
        payload[0] = 0x21; payload[6] = 1; payload[7] = 4;
        AssertError(Transfer(device, MapleProtocol.MDC_JVSCommand, payload));
    }

    [Theory]
    [InlineData(false, 248u, 258u)]
    [InlineData(true, 249u, 258u)]
    public void JvsReceiveCapacityUsesTheActualHeaderLength(bool crazyMode, uint initial, uint expected)
    {
        using var device = new MapleMieImpl();
        device.IoBoards.Add(new Jvs83713551(1, device));
        typeof(MapleMieImpl).GetField("_crazyMode", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(device, crazyMode);
        uint[] pending = (uint[])typeof(MapleMieImpl).GetField("_receiveLength", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(device)!;
        pending[0] = initial;
        var send = typeof(MapleMieImpl).GetMethod("SendJvsMessage", BindingFlags.Instance | BindingFlags.NonPublic)!.CreateDelegate<SendJvs>(device);
        send(1, 0, 1, [0x11]);
        Assert.Equal(expected, pending[0]);
        byte[] response = Transfer(device, MapleProtocol.MDC_JVSCommand, [0x15, 0, 0, 0]);
        // The 23-byte receive header already includes the four-byte Maple reply word.
        Assert.Equal(284, response.Length);
        Assert.Equal(0u, pending[0]);
    }

    [Fact]
    public void InvalidBatchIsValidatedBeforeEepromOrReceiveMutation()
    {
        using var device = new MapleMieImpl();
        uint[] pending = (uint[])typeof(MapleMieImpl).GetField("_receiveLength", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(device)!;
        pending[0] = 4;
        byte[] payload = [0x27, 0, 0, 0, 0, 0, 2, 1, 1, 0x11, 1, 100];
        AssertError(Transfer(device, MapleProtocol.MDC_JVSCommand, payload));
        Assert.Equal(4u, pending[0]);
    }

    private delegate void SendJvs(uint node, uint channel, uint length, ReadOnlySpan<byte> data);

    [Fact]
    public void RfidRejectsAnEmptyInputWithoutReadingIt()
    {
        using var device = new MapleRfidReaderWriterImpl();
        uint output = 0;
        Assert.Equal(4u, device.RawDma(null, 0, &output));
        Assert.Equal(uint.MaxValue, output);
    }

    private static byte[] Transfer(MapleDevice device, uint command, byte[] payload)
    {
        Assert.Equal(0, payload.Length % 4);
        uint[] input = new uint[1 + payload.Length / 4];
        input[0] = command | ((uint)(payload.Length / 4) << 24);
        payload.CopyTo(MemoryMarshal.AsBytes(input.AsSpan())[4..]);
        uint[] output = new uint[257];
        output[^1] = 0xabcdef01;
        uint length;
        fixed (uint* p = input) fixed (uint* q = output) length = device.RawDma(p, (uint)input.Length * 4, q);
        Assert.Equal(0xabcdef01u, output[^1]);
        Assert.InRange(length, 4u, 1024u);
        return MemoryMarshal.AsBytes(output.AsSpan())[..(int)length].ToArray();
    }

    private static void AssertError(byte[] response)
    {
        Assert.Equal(4, response.Length);
        Assert.Equal(MapleProtocol.MDRE_TransmitAgain, BitConverter.ToUInt32(response));
    }

    private sealed class Stateful(int length) : IMapleStatefulPeripheral
    {
        public byte Reply(int player, byte command, ReadOnlySpan<byte> request, Span<byte> response, out int size, out bool relay) { size = length; relay = false; return 5; }
        public void Serialize(BinaryWriter writer) { }
        public void Deserialize(BinaryReader reader, int version) { }
    }

    private sealed class Probe : MapleBase
    {
        internal int Operation;
        internal bool Called;
        internal uint AdvertisedLength;
        internal byte TailByte;
        internal bool PointersReleased => DmaBufferIn == null && DmaBufferOut == null && DmaBufferOutEnd == null && DmaCountOut == null && InMessage == null;
        public override MapleDeviceType DeviceType => MapleDeviceType.None;
        protected override uint Dma(uint command)
        {
            Called = true;
            AdvertisedLength = ReadCount;
            TailByte = ((byte*)InMessage)[1023];
            switch (Operation)
            {
                case 1: R8(); break;
                case 2: R16(); break;
                case 3: R32(); break;
                case 4: Skip(1); break;
                case 5: RBytes(new byte[1]); break;
                case 6: WBytes(new byte[1021]); break;
                case 7: WString("too long", 1); break;
                case 8: for (int i = 0; i < 256; i++) W32(0); break;
            }
            return 5;
        }
    }
}
