using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using RetroMediaLab.Emulation.Sega.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal sealed partial class DreamcastFlashChip(uint size)
    : DreamcastWritableChip(size)
{
    private FlashState _state = FlashState.Normal;

    internal bool IsModified { get; private set; }
    internal void MarkModified() => IsModified = true;
    internal void MarkSaved() => IsModified = false;

    internal bool HasSystemSettings()
    {
        DreamcastFlashSystemConfiguration settings = default;
        return ReadBlock(UserPartition, UserSystemConfiguration, ref settings) != 0
            && (settings.TimeLow != 0 || settings.TimeHigh != 0)
            && (settings.TimeLow != ushort.MaxValue || settings.TimeHigh != ushort.MaxValue)
            && settings.Language <= 5 && settings.Mono <= 1 && settings.AutoStart <= 1;
    }

    internal void ResetUserSettings()
    {
        ErasePartition(UserPartition);
        WriteHeader(UserPartition);
    }

    internal override void Reset() => _state = FlashState.Normal;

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
                    Debug.WriteLine(ExceptionText.Get(CoreErrorResourceKeys.FlashProtectionAddress, address));
                    return (address & 0x1e000) == 0x1a000 ? (byte)1 : (byte)0;
                default:
                    Trace.TraceWarning(ExceptionText.Get(CoreErrorResourceKeys.FlashUnknownSelectAddress, address));
                    return 0;
            }
        }
        return base.Read8(address);
    }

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
                throw new ArgumentOutOfRangeException(nameof(partition), partition,
                    ExceptionText.Get(CoreErrorResourceKeys.FlashInvalidPartition, partition));
        }
    }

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

    internal override void Serialize(BinaryWriter writer)
    {
        writer.Write((int)_state);
        writer.Write(Data);
    }

    internal override void Deserialize(BinaryReader reader)
    {
        _state = (FlashState)reader.ReadInt32();
        reader.BaseStream.ReadExactly(Data);
        MarkSaved();
    }

    private void ErasePartition(int partition)
    {
        GetPartitionInfo(partition, out int offset, out int size);
        Data.Slice(offset, size).Fill(0xff);
        MarkModified();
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
