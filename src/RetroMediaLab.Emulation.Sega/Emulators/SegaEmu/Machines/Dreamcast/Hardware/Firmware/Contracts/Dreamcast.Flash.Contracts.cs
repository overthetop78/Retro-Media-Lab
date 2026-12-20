using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal abstract partial class DreamcastMemoryChip(uint size, uint writeProtectSize = 0)
{
    private readonly byte[] _data = new byte[size];

    internal Span<byte> Data => _data;
    internal ReadOnlyMemory<byte> ReadOnlyData => _data;
    internal uint Size { get; } = size;
    internal uint Mask { get; } = size - 1;
    protected uint WriteProtectSize { get; } = writeProtectSize;
    internal string LoadFilename { get; private set; } = string.Empty;

    internal virtual byte Read8(uint address) => _data[address & Mask];

    internal uint Read(uint address, uint size)
    {
        address &= Mask;
        uint value = 0;
        for (uint i = 0; i < size; i++)
            value |= (uint)Read8(address + i) << (int)(i * 8);
        return value;
    }

    internal partial bool Load(string file);
    internal partial bool Load(string prefix, string names, string title, Func<string, string, string?> findFlash);
    internal partial void Load(ReadOnlySpan<byte> data);
    internal partial void Digest(Span<byte> digest);

    internal virtual void Reset() { }
    internal virtual void Serialize(BinaryWriter writer) { }
    internal virtual void Deserialize(BinaryReader reader) { }
}

internal abstract partial class DreamcastWritableChip(uint size, uint writeProtectSize = 0)
    : DreamcastMemoryChip(size, writeProtectSize)
{
    internal abstract void Write(uint address, uint value, uint size);
    internal partial void Save(string file);
    internal partial void Save(string prefix, string name, string title, Func<string, string, string> getSavePath);
}

internal sealed class DreamcastRomChip(uint size) : DreamcastMemoryChip(size);

internal sealed class DreamcastSramChip(uint size, uint writeProtectSize = 0)
    : DreamcastWritableChip(size, writeProtectSize)
{
    internal override void Write(uint address, uint value, uint size)
    {
        address &= Mask;
        if (address < WriteProtectSize)
            return;

        switch (size)
        {
            case 1:
                Data[(int)address] = (byte)value;
                return;
            case 2:
                BinaryPrimitives.WriteUInt16LittleEndian(Data[(int)address..], (ushort)value);
                return;
            case 4:
                BinaryPrimitives.WriteUInt32LittleEndian(Data[(int)address..], value);
                return;
            default:
                Sh4Machine.Die("invalid access size");
                break;
        }
    }

    internal override void Serialize(BinaryWriter writer) => writer.Write(Data[(int)WriteProtectSize..]);
    internal override void Deserialize(BinaryReader reader) => reader.BaseStream.ReadExactly(Data[(int)WriteProtectSize..]);
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct DreamcastFlashSystemConfiguration
{
    internal ushort BlockId;
    internal ushort TimeLow;
    internal ushort TimeHigh;
    internal sbyte TimeZone;
    internal byte Language;
    internal byte Mono;
    internal byte AutoStart;
    internal fixed byte Unknown2[4];
    internal fixed byte Reserved[50];
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct DreamcastFlashIsp1Block
{
    internal ushort BlockId;
    internal fixed byte Unknown[4];
    internal fixed byte Sega[4];
    internal fixed byte Username[28];
    internal fixed byte Password[16];
    internal fixed byte Phone[8];
    internal ushort Crc;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct DreamcastFlashIsp2Block
{
    internal ushort BlockId;
    internal fixed byte Sega[4];
    internal fixed byte Username[28];
    internal fixed byte Password[16];
    internal fixed byte Phone[12];
    internal ushort Crc;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal unsafe struct DreamcastFlashBbaBlock
{
    internal const byte DhcpMethod = 1;
    internal const byte StaticMethod = 3;

    internal ushort BlockId;
    internal fixed byte Sega[4];
    internal byte Method;
    internal fixed byte Reserved[3];
    internal uint IpAddress;
    internal uint Netmask;
    internal uint Broadcast;
    internal uint Dns1;
    internal uint Dns2;
    internal uint Gateway;
    internal fixed byte Unknown2[28];
    internal ushort Crc;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct DreamcastFlashHeaderBlock
{
    internal fixed byte Magic[16];
    internal byte PartitionId;
    internal byte Version;
    internal fixed byte Reserved[46];
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct DreamcastFlashUserBlock
{
    internal ushort BlockId;
    internal fixed byte Data[60];
    internal ushort Crc;
}

internal sealed partial class DreamcastFlashChip(uint size, uint writeProtectSize = 0)
    : DreamcastWritableChip(size, writeProtectSize)
{
    private static ReadOnlySpan<byte> MagicCookie => "KATANA_FLASH____"u8;
    internal const int BlockSize = 0x40;
    internal const int BitmapBlocks = BlockSize * 8;
    internal const int BitmapBytes = BitmapBlocks * 64;

    internal const int FactoryPartition = 0;
    internal const int ReservedPartition = 1;
    internal const int UserPartition = 2;
    internal const int GamePartition = 3;
    internal const int UnknownPartition = 4;
    internal const int PartitionCount = 5;

    internal const int UserSystemConfiguration = 0x05;
    internal const int UserInternet = 0x80;
    internal const int UserIsp1 = 0xc0;
    internal const int UserIsp2 = 0xc6;
    internal const int UserBba = 0xe0;

    private enum FlashState
    {
        Normal,
        ReadAmdId1,
        ReadAmdId2,
        ByteProgram,
        EraseAmd1,
        EraseAmd2,
        EraseAmd3,
        SelectMode
    }

    private FlashState _state = FlashState.Normal;

    internal override void Reset() => _state = FlashState.Normal;

    internal override partial void Write(uint address, uint value, uint size);

    internal override byte Read8(uint address)
    {
        if (_state == FlashState.SelectMode)
        {
            _state = FlashState.Normal;
            switch (address & 0x43)
            {
                case 0:
                    return 4;
                case 1:
                    return 0xb0;
                case 2:
                    Debug.WriteLine($"Sector protection address {address:x}");
                    return (address & 0x1e000) == 0x1a000 ? (byte)1 : (byte)0;
                default:
                    Trace.TraceWarning($"SelectMode unknown address {address:x}");
                    return 0;
            }
        }
        return base.Read8(address);
    }

    internal partial int WriteBlock<T>(uint partition, uint block, in T data) where T : unmanaged;
    internal partial int ReadBlock<T>(uint partition, uint block, ref T data) where T : unmanaged;

    internal void GetPartitionInfo(int partition, out int offset, out int size)
    {
        switch (partition)
        {
            case FactoryPartition:
                offset = 0x1a000;
                size = 8 * 1024;
                break;
            case ReservedPartition:
                offset = 0x18000;
                size = 8 * 1024;
                break;
            case UserPartition:
                offset = 0x1c000;
                size = 16 * 1024;
                break;
            case GamePartition:
                offset = 0x10000;
                size = 32 * 1024;
                break;
            case UnknownPartition:
                offset = 0;
                size = 64 * 1024;
                break;
            default:
                offset = 0;
                size = 0;
                Sh4Machine.Die("unknown partition");
                break;
        }
    }

    internal partial void Validate();

    private static ushort CrcBlock(ReadOnlySpan<byte> data)
    {
        int checksum = 0xffff;
        for (int i = 0; i < 62; i++)
        {
            checksum ^= data[i] << 8;
            for (int bit = 0; bit < 8; bit++)
                checksum = (checksum & 0x8000) != 0 ? (checksum << 1) ^ 4129 : checksum << 1;
        }
        return (ushort)((~checksum) & 0xffff);
    }

    private static bool ValidateCrc(ReadOnlySpan<byte> user) =>
        BinaryPrimitives.ReadUInt16LittleEndian(user[62..]) == CrcBlock(user);

    private static int NumPhysicalBlocks(int size) => size / BlockSize;
    private static int NumBitmapBlocks(int size) => (int)MathF.Ceiling(size / (float)BitmapBytes);
    private static int NumUserBlocks(int size) => NumPhysicalBlocks(size) - NumBitmapBlocks(size) - 1;

    private static bool IsAllocated(ReadOnlySpan<byte> bitmap, int physical)
    {
        int index = (physical - 1) % BitmapBlocks;
        return (bitmap[index / 8] & (0x80 >> (index % 8))) == 0;
    }

    private static void SetAllocated(Span<byte> bitmap, int physical)
    {
        int index = (physical - 1) % BitmapBlocks;
        bitmap[index / 8] &= (byte)~(0x80 >> (index % 8));
    }

    private void WritePhysicalBlock(int offset, int physical, ReadOnlySpan<byte> data) =>
        data[..BlockSize].CopyTo(Data[(offset + physical * BlockSize)..]);

    private void ReadPhysicalBlock(int offset, int physical, Span<byte> data) =>
        Data.Slice(offset + physical * BlockSize, BlockSize).CopyTo(data);

    private bool ValidateHeader(int offset, uint partition)
    {
        Span<byte> header = stackalloc byte[BlockSize];
        ReadPhysicalBlock(offset, 0, header);
        if (!header[..16].SequenceEqual(MagicCookie))
            return false;
        if (header[16] != partition)
            return false;
        return true;
    }

    private bool ValidateHeader(uint partition)
    {
        GetPartitionInfo((int)partition, out int offset, out _);
        return ValidateHeader(offset, partition);
    }

    private partial int AllocateBlock(int offset, int size);
    private partial int LookupBlock(int offset, int size, uint block);

    internal override void Serialize(BinaryWriter writer)
    {
        writer.Write((int)_state);
        writer.Write(Data[(int)WriteProtectSize..]);
    }

    internal override void Deserialize(BinaryReader reader)
    {
        _state = (FlashState)reader.ReadInt32();
        reader.BaseStream.ReadExactly(Data[(int)WriteProtectSize..]);
    }

    private void ErasePartition(int partition)
    {
        GetPartitionInfo(partition, out int offset, out int size);
        Data.Slice(offset, size).Fill(0xff);
    }

    private void WriteHeader(int partition)
    {
        GetPartitionInfo(partition, out int offset, out _);
        Span<byte> header = stackalloc byte[BlockSize];
        header.Fill(0xff);
        MagicCookie.CopyTo(header);
        header[16] = (byte)partition;
        header[17] = 0;
        WritePhysicalBlock(offset, 0, header);
    }
}
