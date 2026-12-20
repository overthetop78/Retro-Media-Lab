namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sg1000;
internal sealed partial class Sg1000Machine
{
    private Action<int> CreateEightBitFrameScheduler() => new EightBitFrameScheduler(this).Execute;
}
