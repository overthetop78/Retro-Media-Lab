using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Dreamcast.Holly;

internal interface IHollyArcadeDevices
{
    void InitRegisters();
    void ResetRegisters(bool hard);
    void TerminateRegisters();
    uint ReadGdPort(uint address, uint size);
    void WriteGdPort(uint address, uint value, uint size);
    uint ReadModemPort(uint address, uint size);
    void WriteModemPort(uint address, uint value, uint size);
    uint ReadExternalMemory(uint address, uint size);
    void WriteExternalMemory(uint address, uint value, uint size);
}

internal static class HollyArcadeDevices
{
    internal static IHollyArcadeDevices? Naomi { get; set; }
    internal static IHollyArcadeDevices? Atomiswave { get; set; }
    internal static IHollyArcadeDevices? SystemSp { get; set; }

    internal static IHollyArcadeDevices? Find(Sh4PlatformSystem system) => system switch
    {
        Sh4PlatformSystem.Naomi or Sh4PlatformSystem.Naomi2 => Naomi,
        Sh4PlatformSystem.Atomiswave => Atomiswave,
        Sh4PlatformSystem.SystemSp => SystemSp,
        _ => null
    };

    internal static IHollyArcadeDevices Require(Sh4PlatformSystem system) =>
        Find(system) ?? throw new NotSupportedException(system.ToString());
}
