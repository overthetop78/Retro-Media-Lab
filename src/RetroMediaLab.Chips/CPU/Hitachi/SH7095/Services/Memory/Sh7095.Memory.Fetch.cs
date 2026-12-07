using System.Buffers.Binary;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public ushort Fetch16(uint address) => Fetch16(address, out _);

    public ushort Fetch16(uint address, out int waitStates)
    {
        uint area = DecodeCompatibleRegion(address), physical = address & C.PhysicalAddressMask;
        if (area == 6) { waitStates = 0; return BinaryPrimitives.ReadUInt16BigEndian(_cache.AsSpan((int)(address & 4094), 2)); }
        if (area < 2)
        {
            if (_memoryMode == Sh7095MemoryMode.DirectMapped)
            {
                waitStates = area == 0 && (_io[0x92] & 3) == 1 ? 0 : _external.WaitStates(physical, false);
                return _external.Fetch16(physical);
            }
            if (area == 0 && (_io[0x92] & 3) == 1)
            {
                int line = FindLine(physical);
                if (line >= 0) { TouchCacheLine(line); waitStates = 0; return BinaryPrimitives.ReadUInt16BigEndian(_cache.AsSpan(line * 16 + (int)(physical & 14), 2)); }
                waitStates = _external.WaitStates(physical, false);
                line = LoadCacheLine(physical);
                return BinaryPrimitives.ReadUInt16BigEndian(_cache.AsSpan(line * 16 + (int)(physical & 14), 2));
            }
            waitStates = _external.WaitStates(physical, false); return _external.Fetch16(physical);
        }
        waitStates = 0; return Read16(address);
    }
}
