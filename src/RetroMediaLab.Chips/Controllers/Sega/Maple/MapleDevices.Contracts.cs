using System.Buffers.Binary;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal static partial class MapleDevices
{
    internal const uint MFID_0_Input = 0x01000000;
    internal const uint MFID_1_Storage = 0x02000000;
    internal const uint MFID_2_LCD = 0x04000000;
    internal const uint MFID_3_Clock = 0x08000000;
    internal const uint MFID_4_Mic = 0x10000000;
    internal const uint MFID_5_ARGun = 0x20000000;
    internal const uint MFID_6_Keyboard = 0x40000000;
    internal const uint MFID_7_LightGun = 0x80000000;
    internal const uint MFID_8_Vibration = 0x00010000;
    internal const uint MFID_9_Mouse = 0x00020000;
    internal const uint MFID_10_StorageExt = 0x00040000;
    internal const uint MFID_11_Camera = 0x00080000;
    internal const uint MDC_DeviceRequest = 0x01;
    internal const uint MDC_AllStatusReq = 0x02;
    internal const uint MDC_DeviceReset = 0x03;
    internal const uint MDC_DeviceKill = 0x04;
    internal const uint MDC_DeviceStatus = 0x05;
    internal const uint MDC_DeviceAllStatus = 0x06;
    internal const uint MDCF_GetCondition = 0x09;
    internal const uint MDCF_GetMediaInfo = 0x0A;
    internal const uint MDCF_BlockRead = 0x0B;
    internal const uint MDCF_BlockWrite = 0x0C;
    internal const uint MDCF_GetLastError = 0x0D;
    internal const uint MDCF_SetCondition = 0x0E;
    internal const uint MDCF_MICControl = 0x0F;
    internal const uint MDCF_ARGunControl = 0x10;
    internal const uint MDC_JVSUploadFirmware = 0x80;
    internal const uint MDC_JVSGetId = 0x82;
    internal const uint MDC_JVSSelfTest = 0x84;
    internal const uint MDC_JVSCommand = 0x86;
    internal const uint MDRS_JVSNone = 0x00;
    internal const uint MDRS_DeviceStatus = 0x05;
    internal const uint MDRS_DeviceStatusAll = 0x06;
    internal const uint MDRS_DeviceReply = 0x07;
    internal const uint MDRS_DataTransfer = 0x08;
    internal const uint MDRE_UnknownFunction = 0xFE;
    internal const uint MDRE_UnknownCmd = 0xFD;
    internal const uint MDRE_TransmitAgain = 0xFC;
    internal const uint MDRE_FileError = 0xFB;
    internal const uint MDRE_LCDError = 0xFA;
    internal const uint MDRE_ARGunError = 0xF9;
    internal const uint MDRS_JVSGetIdReply = 0x83;
    internal const uint MDRS_JVSSelfTestReply = 0x85;
    internal const uint MDRS_JVSReply = 0x87;
    internal const uint NAOMI_START_KEY = 1 << 15;
    internal const uint NAOMI_SERVICE_KEY = 1 << 14;
    internal const uint NAOMI_UP_KEY = 1 << 13;
    internal const uint NAOMI_DOWN_KEY = 1 << 12;
    internal const uint NAOMI_LEFT_KEY = 1 << 11;
    internal const uint NAOMI_RIGHT_KEY = 1 << 10;
    internal const uint NAOMI_BTN0_KEY = 1 << 9;
    internal const uint NAOMI_BTN1_KEY = 1 << 8;
    internal const uint NAOMI_BTN2_KEY = 1 << 7;
    internal const uint NAOMI_BTN3_KEY = 1 << 6;
    internal const uint NAOMI_BTN4_KEY = 1 << 5;
    internal const uint NAOMI_BTN5_KEY = 1 << 4;
    internal const uint NAOMI_BTN6_KEY = 1 << 3;
    internal const uint NAOMI_BTN7_KEY = 1 << 2;
    internal const uint NAOMI_BTN8_KEY = 1 << 16;
    internal const uint NAOMI_TEST_KEY = 1 << 18;
    internal const uint NAOMI_COIN_KEY = 1 << 19;
    internal const uint NAOMI_RELOAD_KEY = 1 << 17;
    internal const uint AWAVE_START_KEY = 1 << 3;
    internal const uint AWAVE_BTN0_KEY = 1 << 2;
    internal const uint AWAVE_BTN1_KEY = 1 << 1;
    internal const uint AWAVE_BTN2_KEY = 1 << 0;
    internal const uint AWAVE_BTN3_KEY = 1 << 10;
    internal const uint AWAVE_BTN4_KEY = 1 << 9;
    internal const uint AWAVE_UP_KEY = 1 << 4;
    internal const uint AWAVE_DOWN_KEY = 1 << 5;
    internal const uint AWAVE_LEFT_KEY = 1 << 6;
    internal const uint AWAVE_RIGHT_KEY = 1 << 7;
    internal const uint AWAVE_SERVICE_KEY = 1 << 13;
    internal const uint AWAVE_TEST_KEY = 1 << 14;
    internal const uint AWAVE_COIN_KEY = 1 << 16;
    internal const uint AWAVE_TRIGGER_KEY = 1 << 17;

    internal const int PortCount = 4;

    internal static void LimitJoystickMagnitude(int magnitude, ref sbyte x, ref sbyte y)
    {
        float length = (float)x * x + (float)y * y;
        if (length > (float)magnitude * magnitude)
        {
            length = MathF.Sqrt(length) / magnitude;
            x = unchecked((sbyte)MathF.Round(x / length, MidpointRounding.AwayFromZero));
            y = unchecked((sbyte)MathF.Round(y / length, MidpointRounding.AwayFromZero));
        }
    }

    internal static uint Swap32(uint value) => BinaryPrimitives.ReverseEndianness(value);
}

internal enum AtomiswaveKey : uint
{
    Start = MapleDevices.AWAVE_START_KEY,
    Button0 = MapleDevices.AWAVE_BTN0_KEY,
    Button1 = MapleDevices.AWAVE_BTN1_KEY,
    Button2 = MapleDevices.AWAVE_BTN2_KEY,
    Button3 = MapleDevices.AWAVE_BTN3_KEY,
    Button4 = MapleDevices.AWAVE_BTN4_KEY,
    Up = MapleDevices.AWAVE_UP_KEY,
    Down = MapleDevices.AWAVE_DOWN_KEY,
    Left = MapleDevices.AWAVE_LEFT_KEY,
    Right = MapleDevices.AWAVE_RIGHT_KEY,
    Service = MapleDevices.AWAVE_SERVICE_KEY,
    Test = MapleDevices.AWAVE_TEST_KEY,
    Coin = MapleDevices.AWAVE_COIN_KEY,
    Trigger = MapleDevices.AWAVE_TRIGGER_KEY
}

[StructLayout(LayoutKind.Sequential, Pack = 1, Size = 1024)]
internal unsafe struct MapleMessage
{
    internal byte Command;
    internal byte Destination;
    internal byte Origin;
    internal byte Size;
    internal fixed byte Data[1020];

    internal readonly uint GetDataSize() => (uint)Size * 4;

    internal void PushData<T>(T value) where T : unmanaged
    {
        Sh4HostRuntime.Verify(sizeof(T) >= 4, "sizeof(T) >= 4");
        PushData(new ReadOnlySpan<byte>(&value, sizeof(T)));
    }

    internal void PushData(ReadOnlySpan<byte> source)
    {
        int offset = Size * 4;
        fixed (byte* data = Data)
            source.CopyTo(new Span<byte>(data + offset, source.Length));
        offset += source.Length;
        Size = unchecked((byte)((offset + 3) / 4));
    }

    internal T ReadData<T>(int index = 0) where T : unmanaged
    {
        fixed (byte* data = Data)
            return Unsafe.ReadUnaligned<T>(data + index * sizeof(T));
    }
}

internal abstract unsafe partial class MapleDevice : IDisposable
{
    internal byte MaplePort;
    internal byte BusPort;
    internal byte BusId;
    internal byte PlayerNumber;
    internal string LogicalPort = string.Empty;
    internal MapleConfigMap Config = null!;

    internal virtual void OnSetup() { }

    internal abstract uint RawDma(uint* input, uint inputLength, uint* output);

    internal virtual void Serialize(BinaryWriter writer) => writer.Write(PlayerNumber);

    internal virtual void Deserialize(BinaryReader reader, int version) => PlayerNumber = reader.ReadByte();

    internal abstract MapleDeviceType DeviceType { get; }

    internal virtual bool GetLightGunPosition() => false;
    internal virtual ReadOnlyMemory<byte>? GetData() => null;
    internal virtual bool LinkStatus() => true;
}

internal abstract unsafe partial class MapleBase : MapleDevice
{
    protected byte* DmaBufferOut;
    protected uint* DmaCountOut;
    protected MapleMessage* InMessage;
    protected byte* DmaBufferIn;
    protected uint DmaCountIn;

    protected void W8(uint value)
    {
        *DmaBufferOut = (byte)value;
        DmaBufferOut++;
        (*DmaCountOut)++;
    }

    protected void W16(uint value)
    {
        Unsafe.WriteUnaligned(DmaBufferOut, (ushort)value);
        DmaBufferOut += 2;
        *DmaCountOut += 2;
    }

    protected void W32(uint value)
    {
        Unsafe.WriteUnaligned(DmaBufferOut, value);
        DmaBufferOut += 4;
        *DmaCountOut += 4;
    }

    protected void WBytes(ReadOnlySpan<byte> source)
    {
        foreach (byte value in source)
            W8(value);
    }

    protected void WString(string value, uint length)
    {
        uint size = (uint)value.Length;
        Sh4HostRuntime.Verify(length >= size, "length >= size");
        length -= size;
        foreach (char character in value)
            W8(character);
        while (length-- != 0)
            W8(' ');
    }

    protected byte R8()
    {
        byte value = *DmaBufferIn++;
        DmaCountIn--;
        return value;
    }

    protected ushort R16()
    {
        ushort value = Unsafe.ReadUnaligned<ushort>(DmaBufferIn);
        DmaBufferIn += 2;
        DmaCountIn -= 2;
        return value;
    }

    protected uint R32()
    {
        uint value = Unsafe.ReadUnaligned<uint>(DmaBufferIn);
        DmaBufferIn += 4;
        DmaCountIn -= 4;
        return value;
    }

    protected void Skip(uint length)
    {
        DmaBufferIn += length;
        DmaCountIn -= length;
    }

    protected void RBytes(Span<byte> destination)
    {
        for (int i = 0; i < destination.Length; i++)
            destination[i] = R8();
    }

    protected uint ReadCount => DmaCountIn;

    protected uint Dma(uint command, uint* input, uint inputLength, uint* output, ref uint outputLength)
    {
        fixed (uint* count = &outputLength)
        {
            DmaBufferOut = (byte*)output;
            DmaCountOut = count;
            DmaBufferIn = (byte*)input;
            DmaCountIn = inputLength;
            return Dma(command);
        }
    }

    protected abstract uint Dma(uint command);

    internal override uint RawDma(uint* input, uint inputLength, uint* output)
    {
        InMessage = (MapleMessage*)input;
        uint command = input[0] & 0xff;
        uint recipient = (input[0] >> 8) & 0xff;
        uint sender = (input[0] >> 16) & 0xff;
        uint outputLength = 0;
        uint response = Dma(command, input + 1, inputLength - 4, output + 1, ref outputLength);
        if ((recipient & 0x20) != 0)
            recipient |= MapleDeviceHelper.GetAttachedDevices(BusId);
        Sh4HostRuntime.Verify((byte)(outputLength / 4) * 4 == outputLength, "output frame length");
        output[0] = response | (sender << 8) | (recipient << 16) | ((outputLength / 4) << 24);
        return outputLength + 4;
    }
}

internal abstract unsafe partial class MapleBaseMie : MapleBase
{
    internal override partial uint RawDma(uint* input, uint inputLength, uint* output);
    protected override partial uint Dma(uint command);
    protected partial void Reply(byte code, byte sizeWords = 0);
    protected virtual partial void Handle86Subcommand();
    protected virtual void FirmwareLoaded(uint hash) { }
}

internal abstract partial class MapleMie : MapleBaseMie
{
    internal abstract void SetPipe(Sh4SerialPipe? pipe);
    internal abstract void UpdateStatus();
}
internal abstract partial class MapleRfidReaderWriter : MapleBaseMie { }
