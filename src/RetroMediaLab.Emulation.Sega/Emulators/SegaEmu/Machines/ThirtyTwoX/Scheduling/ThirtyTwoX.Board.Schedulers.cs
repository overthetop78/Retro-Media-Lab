namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.ThirtyTwoX;
internal sealed partial class ThirtyTwoXMachine
{
    private Action<int> CreateMegaDriveFrameScheduler() => new MegaDriveFrameScheduler(this).Execute;
    private Action<int> CreateMegaCdFrameScheduler() => new MegaCdFrameScheduler(this).Execute;
    private Action<int> CreateEightBitFrameScheduler() => new EightBitFrameScheduler(this).Execute;
}
