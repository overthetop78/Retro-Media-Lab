namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static bool IsPowerOfTwo(ulong value)
    {
        if (value == 0)
            return false;
        return (value & (value - 1)) == 0;
    }

    internal static int GetPciBar(Rtl8139PciDevice device, int region)
    {
        if (region != Rtl8139PciDevice.RomSlot)
            return Rtl8139PciDevice.BaseAddress0 + region * 4;

        int type = device.Config[Rtl8139PciDevice.HeaderType] & ~Rtl8139PciDevice.HeaderTypeMultiFunction;
        return type == Rtl8139PciDevice.HeaderTypeBridge ? Rtl8139PciDevice.RomAddress1 : Rtl8139PciDevice.RomAddress;
    }

    internal static void RegisterPciBar(IRtl8139Bus bus, Rtl8139PciDevice device, int region, byte type, Rtl8139MemoryRegion memory)
    {
        ulong size = memory.Size;
        bus.ValidatePciBar(region, size);

        ref Rtl8139PciRegion entry = ref device.Regions[region];
        entry.Address = ulong.MaxValue;
        entry.Size = size;
        entry.Type = type;

        ulong writeMask = ~(size - 1);
        if (region == Rtl8139PciDevice.RomSlot)
            writeMask |= Rtl8139PciDevice.RomAddressEnable;

        int address = GetPciBar(device, region);
        Rtl8139PciDevice.SetLong(device.Config.AsSpan(address), type);
        Rtl8139PciDevice.SetLong(device.WriteMask.AsSpan(address), (uint)(writeMask & 0xffffffff));
        Rtl8139PciDevice.SetLong(device.CheckMask.AsSpan(address), uint.MaxValue);
    }
}
