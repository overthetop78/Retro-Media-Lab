namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;

internal static class SaturnInputConstants
{
    internal const byte GunHeader = 0xA0;
    internal const int GunHorizontalOffset = 3, GunVerticalOffset = 5;
    internal const byte ExternalLatchPort1 = 1;
    internal const byte ExternalLatchPort2 = 2;
    internal const int GunWidth = 320, GunHeight = 224;
    internal const int AxisMaximum = short.MaxValue, AxisSpan = AxisMaximum * 2;
    internal const int PhysicalPorts = 2, MultitapSlots = 6, MaximumPlayers = PhysicalPorts * MultitapSlots;
    internal const byte MultitapHeader = 0x16, DisconnectedSlot = 0xff;
}
