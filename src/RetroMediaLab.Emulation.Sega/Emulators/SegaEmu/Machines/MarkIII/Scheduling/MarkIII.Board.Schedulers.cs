namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MarkIII;
internal sealed partial class MarkIIIMachine
{
    private Action<int> CreateEightBitFrameScheduler() => new EightBitFrameScheduler(this).Execute;
}
