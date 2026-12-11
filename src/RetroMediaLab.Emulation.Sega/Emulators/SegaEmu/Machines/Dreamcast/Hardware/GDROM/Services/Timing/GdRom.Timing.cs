namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;

internal static unsafe partial class GdRom
{
    private static int ScheduleMechanical()
    {
        if (_sectorNumber.Status == GD_SEEK)
        {
            _sectorNumber.Status = GD_PAUSE;
            _status.Dsc = 1;
        }
        else if (_sectorNumber.Status == GD_BUSY)
        {
            _sectorNumber.Status = GD_STANDBY;
            _status.Dsc = 1;
        }
        return 0;
    }
}
