using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal abstract partial class DreamcastMemoryChip
{
    internal partial bool Load(string file)
    {
        FileStream stream;
        try
        {
            stream = File.OpenRead(file);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        bool loaded;
        try
        {
            Span<byte> data = Data[(int)WriteProtectSize..];
            loaded = stream.ReadAtLeast(data, data.Length, false) == data.Length;
        }
        finally
        {
            stream.Dispose();
        }
        if (loaded)
            LoadFilename = file;
        return loaded;
    }

    internal partial void Load(ReadOnlySpan<byte> data)
    {
        Sh4Machine.Verify(data.Length == Size - WriteProtectSize);
        data.CopyTo(Data[(int)WriteProtectSize..]);
    }

    internal partial bool Load(string prefix, string names, string title, Func<string, string, string?> findFlash)
    {
        string? path = findFlash(prefix, names);
        if (!string.IsNullOrEmpty(path) && Load(path))
        {
            Trace.TraceInformation($"Loaded {path} as {title}");
            return true;
        }
        return false;
    }

    internal partial void Digest(Span<byte> digest) => MD5.HashData(Data[(int)WriteProtectSize..], digest);
}

internal abstract partial class DreamcastWritableChip
{
    internal partial void Save(string file)
    {
        FileStream stream;
        try
        {
            stream = File.Create(file);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Trace.TraceError($"Cannot save flash/nvmem to file '{file}'");
            return;
        }

        try
        {
            stream.Write(Data[(int)WriteProtectSize..]);
        }
        catch (IOException)
        {
            Trace.TraceError($"Failed or truncated write to flash file '{file}'");
        }
        finally
        {
            stream.Dispose();
        }
    }

    internal partial void Save(string prefix, string name, string title, Func<string, string, string> getSavePath)
    {
        string path = getSavePath(prefix, name);
        Save(path);
        Trace.TraceInformation($"Saved {path} as {title}");
    }
}

internal sealed partial class DreamcastFlashChip
{
    internal override partial void Write(uint address, uint value, uint size)
    {
        if (size != 1)
        {
            Trace.TraceInformation($"invalid access size {size} addr {address:x}");
            return;
        }

        address &= Mask;
        switch (_state)
        {
            case FlashState.Normal:
                switch (value & 0xff)
                {
                    case 0xf0:
                    case 0xff:
                        _state = FlashState.Normal;
                        break;
                    case 0xaa:
                        if ((address & 0xfff) == 0x555 || (address & 0xfff) == 0xaaa)
                            _state = FlashState.ReadAmdId1;
                        break;
                    default:
                        Trace.TraceInformation($"Unknown FlashWrite mode: {value:x}");
                        break;
                }
                break;

            case FlashState.ReadAmdId1:
                if ((address & 0xffff) == 0x02aa && (value & 0xff) == 0x55)
                    _state = FlashState.ReadAmdId2;
                else if ((address & 0xffff) == 0x2aaa && (value & 0xff) == 0x55)
                    _state = FlashState.ReadAmdId2;
                else if ((address & 0xfff) == 0x555 && (value & 0xff) == 0x55)
                    _state = FlashState.ReadAmdId2;
                else
                {
                    if (value != 0xf0)
                        Trace.TraceWarning($"FlashRom: ReadAMDID1 unexpected write @ {address:x}: {value:x}");
                    _state = FlashState.Normal;
                }
                break;

            case FlashState.ReadAmdId2:
                if ((address & 0xffff) == 0x0555 && (value & 0xff) == 0x80)
                    _state = FlashState.EraseAmd1;
                else if ((address & 0xffff) == 0x5555 && (value & 0xff) == 0x80)
                    _state = FlashState.EraseAmd1;
                else if ((address & 0xfff) == 0xaaa && (value & 0xff) == 0x80)
                    _state = FlashState.EraseAmd1;
                else if ((address & 0xffff) == 0x0555 && (value & 0xff) == 0xa0)
                    _state = FlashState.ByteProgram;
                else if ((address & 0xffff) == 0x5555 && (value & 0xff) == 0xa0)
                    _state = FlashState.ByteProgram;
                else if ((address & 0xfff) == 0xaaa && (value & 0xff) == 0xa0)
                    _state = FlashState.ByteProgram;
                else if ((address & 0xffff) == 0x5555 && (value & 0xff) == 0x90)
                    _state = FlashState.SelectMode;
                else
                {
                    if (value != 0xf0)
                        Trace.TraceWarning($"FlashRom: ReadAMDID2 unexpected write @ {address:x}: {value:x}");
                    _state = FlashState.Normal;
                }
                break;

            case FlashState.ByteProgram:
                if ((address & 0x1e000) != 0x1a000 && address >= WriteProtectSize)
                    Data[(int)address] &= (byte)value;
                _state = FlashState.Normal;
                break;

            case FlashState.EraseAmd1:
                if ((address & 0xfff) == 0x555 && (value & 0xff) == 0xaa)
                    _state = FlashState.EraseAmd2;
                else if ((address & 0xfff) == 0xaaa && (value & 0xff) == 0xaa)
                    _state = FlashState.EraseAmd2;
                else
                {
                    if (value != 0xf0)
                        Trace.TraceWarning($"FlashRom: EraseAMD1 unexpected write @ {address:x}: {value:x}");
                    _state = FlashState.Normal;
                }
                break;

            case FlashState.EraseAmd2:
                if ((address & 0xffff) == 0x02aa && (value & 0xff) == 0x55)
                    _state = FlashState.EraseAmd3;
                else if ((address & 0xffff) == 0x2aaa && (value & 0xff) == 0x55)
                    _state = FlashState.EraseAmd3;
                else if ((address & 0xfff) == 0x555 && (value & 0xff) == 0x55)
                    _state = FlashState.EraseAmd3;
                else
                {
                    if (value != 0xf0)
                        Trace.TraceWarning($"FlashRom: EraseAMD2 unexpected write @ {address:x}: {value:x}");
                    _state = FlashState.Normal;
                }
                break;

            case FlashState.EraseAmd3:
                if (((address & 0xfff) == 0x555 && (value & 0xff) == 0x10)
                    || ((address & 0xfff) == 0xaaa && (value & 0xff) == 0x10))
                {
                    Trace.TraceInformation("Erasing Chip!");
                    Span<byte> saved = stackalloc byte[0x2000];
                    Data.Slice(0x1a000, 0x2000).CopyTo(saved);
                    Data[(int)WriteProtectSize..].Fill(0xff);
                    saved.CopyTo(Data[0x1a000..]);
                }
                else if ((value & 0xff) == 0x30)
                {
                    if (address >= WriteProtectSize)
                    {
                        (int offset, int count) = address switch
                        {
                            < 0x10000 => (0, 0x10000),
                            < 0x18000 => (0x10000, 0x8000),
                            < 0x1a000 => (0x18000, 0x2000),
                            < 0x1c000 => (0, 0),
                            < 0x20000 => (0x1c000, 0x4000),
                            _ => (0, 0),
                        };
                        Trace.TraceInformation($"Erase Sector {address:X8}!");
                        if (count != 0)
                            Data.Slice(offset, count).Fill(0xff);
                    }
                }
                else if (value != 0xf0)
                    Trace.TraceWarning($"FlashRom: EraseAMD3 unexpected write @ {address:x}: {value:x}");
                _state = FlashState.Normal;
                break;

            default:
                Trace.TraceWarning($"FlashRom: invalid state. write @ {address:x}: {value:x}");
                _state = FlashState.Normal;
                break;
        }
    }

    internal partial int WriteBlock<T>(uint partition, uint block, in T data) where T : unmanaged
    {
        GetPartitionInfo((int)partition, out int offset, out int size);
        if (!ValidateHeader(offset, partition))
            return 0;

        int physical = LookupBlock(offset, size, block);
        if (physical == 0)
        {
            physical = AllocateBlock(offset, size);
            if (physical == 0)
                return 0;
        }

        Span<byte> user = stackalloc byte[BlockSize];
        MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(in data, 1))[..BlockSize].CopyTo(user);
        BinaryPrimitives.WriteUInt16LittleEndian(user, (ushort)block);
        BinaryPrimitives.WriteUInt16LittleEndian(user[62..], CrcBlock(user));
        WritePhysicalBlock(offset, physical, user);
        return 1;
    }

    internal partial int ReadBlock<T>(uint partition, uint block, ref T data) where T : unmanaged
    {
        GetPartitionInfo((int)partition, out int offset, out int size);
        if (!ValidateHeader(offset, partition))
            return 0;

        int physical = LookupBlock(offset, size, block);
        if (physical == 0)
            return 0;

        ReadPhysicalBlock(offset, physical, MemoryMarshal.AsBytes(MemoryMarshal.CreateSpan(ref data, 1)));
        return 1;
    }

    internal partial void Validate()
    {
        bool valid = true;
        Span<byte> systemInfo = stackalloc byte[16];
        for (uint i = 0; i < systemInfo.Length; i++)
            systemInfo[(int)i] = Read8(0x1a000 + i);
        valid = valid && systemInfo[5..].SequenceEqual("Dreamcast  "u8);

        for (uint i = 0; i < systemInfo.Length; i++)
            systemInfo[(int)i] = Read8(0x1a0a0 + i);
        valid = valid && systemInfo[5..].SequenceEqual("Dreamcast  "u8);

        if (!valid)
        {
            Trace.TraceInformation("DCFlashChip::Validate resetting FLASH_PT_FACTORY");
            "00000Dreamcast  "u8.CopyTo(systemInfo);
            ErasePartition(FactoryPartition);
            systemInfo.CopyTo(Data[0x1a000..]);
            systemInfo.CopyTo(Data[0x1a0a0..]);
        }

        ErasePartition(ReservedPartition);

        if (!ValidateHeader(UserPartition))
        {
            Trace.TraceInformation("DCFlashChip::Validate resetting FLASH_PT_USER");
            ErasePartition(UserPartition);
            WriteHeader(UserPartition);
        }

        if (!ValidateHeader(GamePartition))
        {
            Trace.TraceInformation("DCFlashChip::Validate resetting FLASH_PT_GAME");
            ErasePartition(GamePartition);
            WriteHeader(GamePartition);
        }

        if (!ValidateHeader(UnknownPartition))
        {
            Trace.TraceInformation("DCFlashChip::Validate resetting FLASH_PT_UNKNOWN");
            ErasePartition(UnknownPartition);
            WriteHeader(UnknownPartition);
        }
    }

    private partial int AllocateBlock(int offset, int size)
    {
        Span<byte> bitmap = stackalloc byte[BlockSize];
        int blocks = NumUserBlocks(size);
        int bitmapId = blocks;
        int physical = 1;
        int physicalEnd = 1 + blocks;

        while (physical < physicalEnd)
        {
            if (physical % BitmapBlocks == 1)
                ReadPhysicalBlock(offset, ++bitmapId, bitmap);

            if (!IsAllocated(bitmap, physical))
                break;
            if (LookupBlock(offset, size, BinaryPrimitives.ReadUInt16LittleEndian(
                    Data[(offset + physical * BlockSize)..])) != physical)
                break;
            physical++;
        }

        if (physical >= physicalEnd)
        {
            Trace.TraceWarning("Cannot allocate block in flash. Full?");
            return 0;
        }

        SetAllocated(bitmap, physical);
        WritePhysicalBlock(offset, bitmapId, bitmap);
        return physical;
    }

    private partial int LookupBlock(int offset, int size, uint block)
    {
        Span<byte> bitmap = stackalloc byte[BlockSize];
        int blocks = NumUserBlocks(size);
        int bitmapId = 1 + blocks;
        int physical = 1;
        int physicalEnd = bitmapId;
        int result = 0;
        Span<byte> user = stackalloc byte[BlockSize];

        while (physical < physicalEnd)
        {
            if (physical % BitmapBlocks == 1)
                ReadPhysicalBlock(offset, bitmapId++, bitmap);

            if (!IsAllocated(bitmap, physical))
                break;

            ReadPhysicalBlock(offset, physical, user);
            if (BinaryPrimitives.ReadUInt16LittleEndian(user) == block)
            {
                if (!ValidateCrc(user))
                    Trace.TraceWarning($"flash_lookup_block physical block {physical} has an invalid crc");
                else
                    result = physical;
            }

            physical++;
        }

        return result;
    }
}
