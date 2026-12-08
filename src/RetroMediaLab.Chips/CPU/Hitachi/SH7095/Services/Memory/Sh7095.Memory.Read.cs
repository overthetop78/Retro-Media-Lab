using System.Buffers.Binary;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public byte Read8(uint address)
    {
        if (address >= C.InternalRegisterStart)
        {
            int offset = (int)(address & 511);
            if (IsUbcRegister(address)) return ReadUnsupportedUbcByte(offset);
            SynchronizeInternalRead(offset, 1);
            return ReadInternalByte(offset);
        }
        uint area = DecodeCompatibleRegion(address);
        if (area == 6) return _cache[address & 4095];
        if (area == 3) return (byte)(ReadAddressArray(address) >> ((3 - (int)(address & 3)) * 8));
        uint physical = address & C.PhysicalAddressMask;
        if (_memoryMode == Sh7095MemoryMode.DirectMapped && area < 2) return _external.Read8(physical);
        if (area == 0 && (_io[0x92] & 5) == 1)
        {
            int line = FindLine(physical);
            if (line < 0) line = LoadCacheLine(physical);
            else TouchCacheLine(line);
            return _cache[line * 16 + (physical & 15)];
        }
        return _external.Read8(physical);
    }

    public ushort Read16(uint a)
    {
        if (a >= C.InternalRegisterStart && IsUbcRegister16(a)) return ReadUbc16((int)(a & 511));
        if (a is >= 0xffffffe2 and <= 0xfffffffa && (a & 3) == 2)
        { SynchronizePeripherals(); return (ushort)ReadBscRegister(a - 2); }
        uint region = DecodeCompatibleRegion(a);
        if (a is >= 0xfffffe00 and <= 0xfffffffe)
        {
            int offset = (int)(a & 511); SynchronizeInternalRead(offset, 2);
            return (ushort)(ReadInternalByte(offset) << 8 | ReadInternalByte(offset + 1));
        }
        if ((region) == 6) return BinaryPrimitives.ReadUInt16BigEndian(_cache.AsSpan((int)(a & 4094), 2));
        if (region < 2 && (_memoryMode == Sh7095MemoryMode.DirectMapped || a >= 0x20000000 || (_io[0x92] & 5) != 1)) return _external.Read16(a & 0x1fffffff);
        if (a < 0x20000000 && (a & 15) <= 14)
        {
            int line = FindLine(a); if (line < 0) line = LoadCacheLine(a);
            else TouchCacheLine(line);
            return BinaryPrimitives.ReadUInt16BigEndian(_cache.AsSpan(line * 16 + (int)(a & 15), 2));
        }
        return (ushort)((Read8(a) << 8) | Read8(a + 1));
    }

    public uint Read32(uint a)
    {
        if (a == 0xffffffb0) { SynchronizePeripherals(); return ReadDmaOperation(); }
        if (a >= C.InternalRegisterStart && IsUbcRegister32(a)) return Io32((int)(a & 511));
        if (IsBscRegister(a)) { SynchronizePeripherals(); return ReadBscRegister(a); }
        uint region = DecodeCompatibleRegion(a);
        if (a is >= 0xfffffe00 and <= 0xfffffffc)
        {
            int offset = (int)(a & 511); SynchronizeInternalRead(offset, 4);
            return (uint)(ReadInternalByte(offset) << 24 | ReadInternalByte(offset + 1) << 16 | ReadInternalByte(offset + 2) << 8 | ReadInternalByte(offset + 3));
        }
        if ((region) == 6) return BinaryPrimitives.ReadUInt32BigEndian(_cache.AsSpan((int)(a & 4092), 4));
        if (region < 2 && (_memoryMode == Sh7095MemoryMode.DirectMapped || a >= 0x20000000 || (_io[0x92] & 5) != 1)) return _external.Read32(a & 0x1fffffff);
        if (a < 0x20000000 && (a & 15) <= 12)
        {
            int line = FindLine(a); if (line < 0) line = LoadCacheLine(a);
            else TouchCacheLine(line);
            return BinaryPrimitives.ReadUInt32BigEndian(_cache.AsSpan(line * 16 + (int)(a & 15), 4));
        }
        return (uint)Read16(a) << 16 | Read16(a + 2);
    }
}
