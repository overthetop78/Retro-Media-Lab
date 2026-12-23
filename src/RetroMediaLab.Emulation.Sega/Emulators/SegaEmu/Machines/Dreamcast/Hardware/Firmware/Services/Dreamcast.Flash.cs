using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;
using RetroMediaLab.Emulation.Sega.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal sealed partial class DreamcastFlashChip
{
    internal override void Write(uint address, uint value, uint size)
    {
        if (size != 1)
        {
            Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.FlashInvalidAccessSize, size, address));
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
                        Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.FlashUnknownWriteMode, value));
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
                        Trace.TraceWarning(ExceptionText.Get(CoreErrorResourceKeys.FlashUnexpectedWrite, nameof(FlashState.ReadAmdId1), address, value));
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
                        Trace.TraceWarning(ExceptionText.Get(CoreErrorResourceKeys.FlashUnexpectedWrite, nameof(FlashState.ReadAmdId2), address, value));
                    _state = FlashState.Normal;
                }
                break;

            case FlashState.ByteProgram:
                if ((address & 0x1e000) != 0x1a000)
                {
                    byte programmed = (byte)(Data[(int)address] & value);
                    if (Data[(int)address] != programmed)
                    {
                        Data[(int)address] = programmed;
                        MarkModified();
                    }
                }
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
                        Trace.TraceWarning(ExceptionText.Get(CoreErrorResourceKeys.FlashUnexpectedWrite, nameof(FlashState.EraseAmd1), address, value));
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
                        Trace.TraceWarning(ExceptionText.Get(CoreErrorResourceKeys.FlashUnexpectedWrite, nameof(FlashState.EraseAmd2), address, value));
                    _state = FlashState.Normal;
                }
                break;

            case FlashState.EraseAmd3:
                if (((address & 0xfff) == 0x555 && (value & 0xff) == 0x10)
                    || ((address & 0xfff) == 0xaaa && (value & 0xff) == 0x10))
                {
                    Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.FlashEraseChip));
                    Span<byte> saved = stackalloc byte[0x2000];
                    Data.Slice(0x1a000, 0x2000).CopyTo(saved);
                    Data.Fill(0xff);
                    saved.CopyTo(Data[0x1a000..]);
                    MarkModified();
                }
                else if ((value & 0xff) == 0x30)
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
                    Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.FlashEraseSector, address));
                    if (count != 0)
                    {
                        Data.Slice(offset, count).Fill(0xff);
                        MarkModified();
                    }
                }
                else if (value != 0xf0)
                    Trace.TraceWarning(ExceptionText.Get(CoreErrorResourceKeys.FlashUnexpectedWrite, nameof(FlashState.EraseAmd3), address, value));
                _state = FlashState.Normal;
                break;

            default:
                Trace.TraceWarning(ExceptionText.Get(CoreErrorResourceKeys.FlashInvalidStateWrite, address, value));
                _state = FlashState.Normal;
                break;
        }
    }

    internal int WriteBlock<T>(uint partition, uint block, in T data) where T : unmanaged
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
        MarkModified();
        return 1;
    }

    internal int ReadBlock<T>(uint partition, uint block, ref T data) where T : unmanaged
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

    internal void Validate()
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
            Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.FlashResetPartition, FactoryPartition));
            "00000Dreamcast  "u8.CopyTo(systemInfo);
            ErasePartition(FactoryPartition);
            systemInfo.CopyTo(Data[0x1a000..]);
            systemInfo.CopyTo(Data[0x1a0a0..]);
        }

        ErasePartition(ReservedPartition);

        if (!ValidateHeader(UserPartition))
        {
            Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.FlashResetPartition, UserPartition));
            ErasePartition(UserPartition);
            WriteHeader(UserPartition);
        }

        if (!ValidateHeader(GamePartition))
        {
            Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.FlashResetPartition, GamePartition));
            ErasePartition(GamePartition);
            WriteHeader(GamePartition);
        }

        if (!ValidateHeader(UnknownPartition))
        {
            Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.FlashResetPartition, UnknownPartition));
            ErasePartition(UnknownPartition);
            WriteHeader(UnknownPartition);
        }
    }

    private int AllocateBlock(int offset, int size)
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
            Trace.TraceWarning(ExceptionText.Get(CoreErrorResourceKeys.FlashAllocationFull));
            return 0;
        }

        SetAllocated(bitmap, physical);
        WritePhysicalBlock(offset, bitmapId, bitmap);
        return physical;
    }

    private int LookupBlock(int offset, int size, uint block)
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
                    Trace.TraceWarning(ExceptionText.Get(CoreErrorResourceKeys.FlashInvalidBlockCrc, physical));
                else
                    result = physical;
            }

            physical++;
        }

        return result;
    }
}
