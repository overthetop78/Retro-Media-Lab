namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sc3000;
internal sealed partial class Sc3000Machine
{
    private Action<int> CreateEightBitFrameScheduler() => new EightBitFrameScheduler(this).Execute;
}
