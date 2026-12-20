namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.GameGear;
internal sealed partial class GameGearMachine
{
    private Action<int> CreateEightBitFrameScheduler() => new EightBitFrameScheduler(this).Execute;
}
