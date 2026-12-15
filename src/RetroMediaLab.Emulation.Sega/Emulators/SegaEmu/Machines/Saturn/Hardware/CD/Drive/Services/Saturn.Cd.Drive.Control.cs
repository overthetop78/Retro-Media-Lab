namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Drive;

internal sealed partial class SaturnCdDrive
{
    public void Reset()
    {
        _drive = new SaturnCdDriveState();

        _communication = CommunicationState.Reset;
    }
}
