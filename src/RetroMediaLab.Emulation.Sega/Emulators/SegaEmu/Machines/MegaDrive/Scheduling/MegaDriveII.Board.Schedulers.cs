namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaDrive;
internal sealed partial class MegaDriveIIMachine
{
    private Action<int> CreateMegaDriveFrameScheduler() => new MegaDriveFrameScheduler(this).Execute;
    private Action<int> CreateMegaCdFrameScheduler() => new MegaCdFrameScheduler(this).Execute;
    private Action<int> CreateEightBitFrameScheduler() => new EightBitFrameScheduler(this).Execute;
}
