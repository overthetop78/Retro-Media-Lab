using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Contracts;
using System.Buffers.Binary;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public ushort Fetch16(uint address) => Fetch16(address, out _);

    public ushort Fetch16(uint address, out int waitStates)
    {
        uint area = DecodeCompatibleRegion(address), physical = address & Sh7095Constants.PhysicalAddressMask;
        if (_physicalBus is not null && IsPhysicalAddress(address)
            && (_memoryMode == Sh7095MemoryMode.DirectMapped || area != 0 || (_io[0x92] & 1) == 0))
        {
            waitStates = 0;
            return (ushort)ReadPhysicalBus(address, 2, Sh7095BusCycleType.InstructionFetch);
        }
        if (area == 6) { waitStates = 0; return BinaryPrimitives.ReadUInt16BigEndian(_cache.AsSpan((int)(address & 4094), 2)); }
        if (area < 2)
        {
            if (_memoryMode == Sh7095MemoryMode.DirectMapped)
            {
                waitStates = area == 0 && (_io[0x92] & 3) == 1 ? 0 : _external.WaitStates(physical, false);
                return _external.Fetch16(physical);
            }
            if (area == 0 && (_io[0x92] & 1) != 0)
            {
                int line = FindLine(physical);
                if (line >= 0)
                {
                    TouchCacheLine(line); waitStates = 0;
                    int offset = (int)(physical & 14);
                    if (_physicalBus is not null && IsLittleEndianCacheAddress(physical)) offset ^= 2;
                    return BinaryPrimitives.ReadUInt16BigEndian(_cache.AsSpan(line * 16 + offset, 2));
                }
                if ((_io[0x92] & 2) != 0)
                {
                    if (_physicalBus is not null && IsPhysicalAddress(address))
                    { waitStates = 0; return (ushort)ReadPhysicalBus(address, 2, Sh7095BusCycleType.InstructionFetch); }
                    waitStates = _external.WaitStates(physical, false); return _external.Fetch16(physical);
                }
                waitStates = 0; // The fill itself advances the bus clocks.
                line = LoadCacheLine(physical, Sh7095BusCycleType.InstructionFetch);
                int filledOffset = (int)(physical & 14);
                if (_physicalBus is not null && IsLittleEndianCacheAddress(physical)) filledOffset ^= 2;
                return BinaryPrimitives.ReadUInt16BigEndian(_cache.AsSpan(line * 16 + filledOffset, 2));
            }
            waitStates = _external.WaitStates(physical, false); return _external.Fetch16(physical);
        }
        waitStates = 0; return Read16(address);
    }
}
