using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

[StructLayout(LayoutKind.Sequential, Pack = 1, Size = 1024)]
public unsafe struct MapleMessage
{
    public byte Command;
    public byte Destination;
    public byte Origin;
    public byte Size;
    public fixed byte Data[1020];

    public readonly uint GetDataSize() => (uint)Size * 4;

    public void PushData<T>(T value) where T : unmanaged
    {
        Sh4HostRuntime.Verify(sizeof(T) >= 4, "sizeof(T) >= 4");
        PushData(new ReadOnlySpan<byte>(&value, sizeof(T)));
    }

    public void PushData(ReadOnlySpan<byte> source)
    {
        int offset = Size * 4;
        fixed (byte* data = Data)
            source.CopyTo(new Span<byte>(data + offset, source.Length));
        offset += source.Length;
        Size = unchecked((byte)((offset + 3) / 4));
    }

    public T ReadData<T>(int index = 0) where T : unmanaged
    {
        fixed (byte* data = Data)
            return Unsafe.ReadUnaligned<T>(data + index * sizeof(T));
    }
}

public abstract unsafe partial class MapleDevice : IDisposable
{
    protected internal byte MaplePort;
    protected internal byte BusPort;
    protected internal byte BusId;
    internal byte PlayerNumber;
    protected internal string LogicalPort = string.Empty;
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

public abstract unsafe partial class MapleBase : MapleDevice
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
