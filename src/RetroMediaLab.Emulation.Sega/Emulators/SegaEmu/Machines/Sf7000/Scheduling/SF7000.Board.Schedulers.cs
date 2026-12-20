namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services;
internal sealed partial class Sf7000Machine
{
    private Action<int> CreateEightBitFrameScheduler() => new EightBitFrameScheduler(this).Execute;
}
