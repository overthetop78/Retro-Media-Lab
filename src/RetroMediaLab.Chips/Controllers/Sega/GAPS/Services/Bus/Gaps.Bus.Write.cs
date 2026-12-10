using System.Buffers.Binary;
using System.Diagnostics;
using RetroMediaLab.Chips.Network.Realtek.RTL8139;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    public void WriteMem(uint address, uint data, uint size)
    {
        Span<byte> bytes = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, data);
        if ((address & GapsRamBaseMask) == GapsRamBase)
        {
            WriteMemory(address, data, size);
            return;
        }

        Debug.WriteLine($"bba_WriteMem<{size}> {address:x6} = {data:x}");
        switch (address & 0xffff00)
        {
            case GapsBridge:
            case GapsBridge + 0x100:
                address &= GapsBridgeSize - 1;
                bytes[..(int)size].CopyTo(Registers.AsSpan((int)address));
                switch (address)
                {
                    case GapsInterruptEnable:
                        SetInterrupt();
                        break;
                    case GapsReset:
                        if ((data & 1) != 0)
                        {
                            Trace.TraceInformation("BBA: GAPS reset");
                            _resetDevice();
                        }
                        break;
                    case GapsDmaOffset:
                        _dmaOffset = data & GapsRamMask;
                        break;
                }
                break;
            case GapsPciConfig:
                _device?.WritePciConfiguration(address & (GapsPciConfigSize - 1), data, size);
                Debug.WriteLine($"pcidev->config(w{size}) {address & (GapsPciConfigSize - 1):x2} {data:x}");
                break;
            case GapsRtlRegisters:
                _device!.WritePort(address & (GapsRtlRegistersSize - 1), data, size);
                break;
            default:
                Trace.TraceInformation($"bba_WriteMem<{size}> address {address:x} unknown (data {data:x})");
                break;
        }
    }

}
