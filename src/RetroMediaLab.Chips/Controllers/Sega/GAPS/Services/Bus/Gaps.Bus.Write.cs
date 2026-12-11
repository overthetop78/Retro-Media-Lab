using System.Buffers.Binary;
using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    public void WriteMem(
        uint address,
        uint data,
        uint size)
    {
        if (size is not (1 or 2 or 4))
            throw new ArgumentOutOfRangeException(nameof(size));

        if ((address & GapsRamBaseMask) == GapsRamBase)
        {
            WriteMemory(address, data, size);
            return;
        }

        switch (address & 0xFFFF00)
        {
            case GapsBridge:
            case GapsBridge + 0x100:
            {
                address &= GapsBridgeSize - 1;

                int offset = (int)address;
                if (offset > Registers.Length - (int)size)
                    return;
                Span<byte> registers = Registers.AsSpan(offset);
                switch (size)
                {
                    case 1:
                        registers[0] = unchecked((byte)data);
                        break;
                    case 2:
                        BinaryPrimitives.WriteUInt16LittleEndian(registers, unchecked((ushort)data));
                        break;
                    case 4:
                        BinaryPrimitives.WriteUInt32LittleEndian(registers, data);
                        break;
                }

                switch (address)
                {
                    case GapsInterruptEnable:
                        SetInterrupt();
                        break;

                    case GapsReset:
                        if ((data & 1) != 0)
                        {
                            Trace.TraceInformation(
                                "BBA: GAPS reset");

                            _resetDevice();
                        }
                        break;

                    case GapsDmaOffset:
                        _dmaOffset = data & GapsRamMask;
                        break;
                }

                break;
            }

            case GapsPciConfig:
                _device?.WritePciConfiguration(
                    address & (GapsPciConfigSize - 1),
                    data,
                    size);
                break;

            case GapsRtlRegisters:
                _device?.WritePort(
                    address & (GapsRtlRegistersSize - 1),
                    data,
                    size);
                break;

            default:
                Trace.TraceInformation(
                    $"bba_WriteMem<{size}> address " +
                    $"{address:x} unknown (data {data:x})");
                break;
        }
    }
}
