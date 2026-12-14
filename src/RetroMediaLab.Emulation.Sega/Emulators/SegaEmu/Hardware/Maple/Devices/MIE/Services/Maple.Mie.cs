using RetroMediaLab.Chips.CPU.Hitachi.SH4;













namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal abstract partial class MapleMie : MapleBaseMie
{
    internal abstract void SetPipe(Sh4SerialPipe? pipe);

    internal abstract void UpdateStatus();

}

internal abstract unsafe partial class MapleMie
{
    internal static MapleDevice Create() => new MapleMieImpl();

}
