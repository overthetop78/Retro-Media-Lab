namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;

internal sealed partial class Bba
{
    public void SetInterrupt(int level) => _gaps.SetPciIrq(level);
    public void ValidatePciBar(int region, ulong size) => _host.ValidatePciBar(region, size);

}
