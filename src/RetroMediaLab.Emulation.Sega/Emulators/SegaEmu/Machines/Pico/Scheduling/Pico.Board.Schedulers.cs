namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Pico;
internal sealed partial class PicoMachine
{
    private Action<int> CreateMegaDriveFrameScheduler() => new MegaDriveFrameScheduler(this).Execute;
}
