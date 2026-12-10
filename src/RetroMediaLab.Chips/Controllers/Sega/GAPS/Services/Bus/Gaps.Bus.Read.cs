using System.Buffers.Binary;
using System.Diagnostics;
using RetroMediaLab.Chips.Network.Realtek.RTL8139;

namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public sealed partial class Gaps
{
    public uint ReadMem(uint address, uint size)
    {
        Span<byte> bytes = stackalloc byte[sizeof(uint)];
        bytes.Clear();
        if ((address & GapsRamBaseMask) == GapsRamBase)
            return ReadMemory(address, size);

        Debug.WriteLine($"bba_ReadMem<{size}> {address:x6}");
        switch (address & 0xffff00)
        {
            case GapsBridge:
            case GapsBridge + 0x100:
                address &= GapsBridgeSize - 1;
                Registers.AsSpan((int)address, (int)size).CopyTo(bytes);
                uint data = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
                return address == GapsReset ? data & 0xff : data;
            case GapsPciConfig:
                return ReadPciConfiguration(address, size);
            case GapsRtlRegisters:
                return (uint)_device!.ReadPort(address & (GapsRtlRegistersSize - 1), size);
            default:
                Trace.TraceInformation($"bba_ReadMem<{size}> address {address:x} unknown");
                return uint.MaxValue;
        }
    }

}
