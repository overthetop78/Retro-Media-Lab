using System.Buffers.Binary;
using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    public uint ReadMem(uint address, uint size)
    {
        if (size is not (1 or 2 or 4))
        {
            throw new ArgumentOutOfRangeException(
                nameof(size));
        }

        if ((address & GapsRamBaseMask) == GapsRamBase)
            return ReadMemory(address, size);

        switch (address & 0xFFFF00)
        {
            case GapsBridge:
            case GapsBridge + 0x100:
            {
                int offset = (int)(
                    address & (GapsBridgeSize - 1));

                if (offset > GapsBridgeSize - (int)size)
                    return UnmappedRead(size);

                uint data = ReadLittleEndian(
                    Registers.AsSpan(offset), size);

                return offset == GapsReset
                    ? data & 0xFF
                    : data;
            }

            case GapsPciConfig:
                return ReadPciConfiguration(address, size);

            case GapsRtlRegisters:
                return _device is { } device
                    ? (uint)device.ReadPort(
                        address & (GapsRtlRegistersSize - 1),
                        size)
                    : UnmappedRead(size);

            default:
                return uint.MaxValue;
        }
    }

    private static uint ReadLittleEndian(
        ReadOnlySpan<byte> source,
        uint size)
    {
        return size switch
        {
            1 => source[0],

            2 => BinaryPrimitives
                .ReadUInt16LittleEndian(source),

            4 => BinaryPrimitives
                .ReadUInt32LittleEndian(source),

            _ => throw new ArgumentOutOfRangeException(
                nameof(size))
        };
    }

    private static uint UnmappedRead(uint size)
    {
        return size switch
        {
            1 => 0xFFu,
            2 => 0xFFFFu,
            _ => uint.MaxValue
        };
    }
}
