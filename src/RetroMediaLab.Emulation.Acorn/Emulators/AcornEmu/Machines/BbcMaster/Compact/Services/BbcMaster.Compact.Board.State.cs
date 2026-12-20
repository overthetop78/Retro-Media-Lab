namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Compact;

internal sealed partial class BbcMasterCompactBoard
{
    public Type? StateType => null;

    public object CaptureState() => throw new NotSupportedException();

    public void RestoreState(object state) => throw new NotSupportedException();
}
