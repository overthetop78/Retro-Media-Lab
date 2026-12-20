namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd;
internal sealed partial class MegaCdThirtyTwoXMachine
{
    private Action<int> CreateMegaDriveFrameScheduler() => new MegaDriveFrameScheduler(this).Execute;
    private Action<int> CreateMegaCdFrameScheduler() => new MegaCdFrameScheduler(this).Execute;
    private Action<int> CreateEightBitFrameScheduler() => new EightBitFrameScheduler(this).Execute;
}
