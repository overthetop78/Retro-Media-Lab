using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public void Write8(uint address, byte value)
    {
        if (address >= Sh7095Constants.InternalRegisterStart)
        {
            if (IsUbcRegister(address)) return;
            if (!SynchronizeRegisterAccess()) return;
            uint generation = _signalGeneration;
            WriteInternalByte((int)(address & 511), value);
            if (generation == _signalGeneration) SchedulePeripheralEvent();
            return;
        }
        uint area = DecodeCompatibleRegion(address);
        if (area == 6)
        {
            int offset = (int)(address & 4095);
            if (_cache[offset] != value)
            {
                _codeVersions[address >> 4 & 255]++;
                if ((_compiledCacheWords[offset >> 4] & (1 << (offset >> 1 & 7))) != 0) _codeEpochCounter++;
            }
            _cache[offset] = value; return;
        }
        if (area == 2) { Purge(address); return; }
        if (area == 3)
        {
            WriteAddressArray(address); return;
        }
        uint physical = address & Sh7095Constants.PhysicalAddressMask;
        if (_memoryMode == Sh7095MemoryMode.DirectMapped && area < 2) { if (_physicalBus is not null && IsPhysicalAddress(address)) WritePhysicalBus(address, 1, value); else _external.Write8(physical, value); return; }
        int cached = FindLine(physical);
        if (cached >= 0)
        {
            TouchCacheLine(cached);
            int offset = cached * 16 + (int)(physical & 15);
            if (_physicalBus is not null && IsLittleEndianCacheAddress(physical)) offset ^= 3;
            if (_cache[offset] != value)
            {
                _codeVersions[cached]++;
                if ((_compiledCacheWords[cached] & (1 << (offset >> 1 & 7))) != 0) _codeEpochCounter++;
            }
            _cache[offset] = value;
        }
        if (_physicalBus is not null && IsPhysicalAddress(address)) WritePhysicalBus(address, 1, value); else _external.Write8(physical, value);
    }
    public void Write16(uint a, ushort v)
    {
        if (_physicalBus is not null && a is >= 0xffff8000 and < 0xffffc000 && (a & 1) == 0) { WriteSdramMode(a); return; }
        if (a >= Sh7095Constants.InternalRegisterStart)
        {
            if (a is 0xffffff08 or 0xffffff0a or 0xffffff0c or 0xffffff0e)
            {
                if (!WaitForDivision()) return;
                uint aligned = a & ~3u;
                uint old = Io32((int)(aligned & 511));
                ApplyDivisionRegister(aligned, (a & 2) == 0 ? (uint)v << 16 | (old & 0xffff) : old & 0xffff0000 | v);
                return;
            }
            if (a is >= 0xffffff00 and < 0xffffff20) return;
            if (IsUbcRegister16(a)) { SetUbc16((int)(a & 511), v); return; }
        }
        if (a >= 0xffffffe0) return;
        if (a == 0xfffffe82)
        {
            if (!SynchronizeRegisterAccess()) return;
            uint writeGeneration = _signalGeneration;
            WriteWatchdogReset(v);
            if (writeGeneration == _signalGeneration) SchedulePeripheralEvent();
            return;
        }
        if (a == 0xfffffe80)
        {
            if (!SynchronizeRegisterAccess()) return;
            uint writeGeneration = _signalGeneration;
            WriteWatchdog(v);
            if (writeGeneration == _signalGeneration) { UpdateInterrupt(); SchedulePeripheralEvent(); }
            return;
        }
        if (DecodeCompatibleRegion(a) < 2 && a < 0xfffffe00)
        {
            if (_memoryMode == Sh7095MemoryMode.DirectMapped) { if (_physicalBus is not null && IsPhysicalAddress(a)) WritePhysicalBus(a, 2, v); else _external.Write16(a & 0x1fffffff, v); return; }
            uint p = a & 0x1fffffff;
            if ((p & 1) == 0) UpdateCached16(p, v);
            else { UpdateCached(p, (byte)(v >> 8)); UpdateCached(p + 1, (byte)v); }
            if (_physicalBus is not null && IsPhysicalAddress(a)) WritePhysicalBus(a, 2, v); else _external.Write16(p, v); return;
        }
        if ((a >> 29) == 6 && (a & 1) == 0) { WriteDataArray16(a, v); return; }
        uint generation = _signalGeneration;
        Write8(a, (byte)(v >> 8));
        if (generation != _signalGeneration) return;
        Write8(a + 1, (byte)v);
    }
    public void Write32(uint a, uint v)
    {
        if (a >= 0xffffff80 && IsDmaChannelRegister(a))
        {
            if (!SynchronizeRegisterAccess()) return;
            uint writeGeneration = _signalGeneration;
            WriteDmaChannelRegister(a, v);
            if (writeGeneration == _signalGeneration) SchedulePeripheralEvent();
            return;
        }
        if (a is 0xffffffa0 or 0xffffffa8)
        {
            int offset = (int)(a & 511); uint next = v & 0x7f;
            if (Io32(offset) != next) { SetIo32(offset, next); UpdateInterrupt(); }
            return;
        }
        if (a == 0xffffffb0)
        {
            if (!SynchronizeRegisterAccess()) return;
            uint writeGeneration = _signalGeneration;
            WriteDmaOperation(v);
            if (writeGeneration == _signalGeneration) SchedulePeripheralEvent();
            return;
        }
        // Preserve the existing big-endian longword storage; exception/control semantics are a separate UBC stage.
        if (a >= Sh7095Constants.InternalRegisterStart)
        {
            if (IsDivisionRegister(a)) { WriteDivisionRegister(a, v); return; }
            if (IsUbcRegister32(a)) { WriteUbc32((int)(a & 511), v); return; }
        }
        // WDT protected registers accept word transfers only (manual 12.2.4).
        if (a is 0xfffffe80 or 0xfffffe82) return;
        if (IsBscRegister(a))
        {
            if (!SynchronizeRegisterAccess()) return;
            uint writeGeneration = _signalGeneration;
            WriteBscRegister(a, v);
            if (writeGeneration == _signalGeneration) SchedulePeripheralEvent();
            return;
        }
        uint region = DecodeCompatibleRegion(a);
        if (region == 6 && (a & 3) == 0) { WriteDataArray32(a, v); return; }
        if ((region) == 3) { WriteAddressArray(a, v); return; }
        if (region < 2)
        {
            if (_memoryMode == Sh7095MemoryMode.DirectMapped) { if (_physicalBus is not null && IsPhysicalAddress(a)) WritePhysicalBus(a, 4, v); else _external.Write32(a & 0x1fffffff, v); return; }
            uint p = a & 0x1fffffff;
            if ((p & 3) == 0) UpdateCached32(p, v);
            else for (int i = 0; i < 4; i++) UpdateCached(p + (uint)i, (byte)(v >> ((3 - i) * 8)));
            if (_physicalBus is not null && IsPhysicalAddress(a)) WritePhysicalBus(a, 4, v); else _external.Write32(p, v); return;
        }
        uint generation = _signalGeneration;
        Write16(a, (ushort)(v >> 16));
        if (generation != _signalGeneration) return;
        Write16(a + 2, (ushort)v);
    }
}
