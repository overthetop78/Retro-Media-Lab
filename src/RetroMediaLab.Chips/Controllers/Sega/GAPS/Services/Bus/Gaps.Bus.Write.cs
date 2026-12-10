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

                Span<byte> bytes = stackalloc byte[4];

                BinaryPrimitives.WriteUInt32LittleEndian(
                    bytes, data);

                bytes[..(int)size].CopyTo(
                    Registers.AsSpan((int)address));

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
