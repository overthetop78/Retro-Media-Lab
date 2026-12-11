namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;

internal static unsafe partial class GdRom
{
    private static void SetCommandInterrupt(bool asserted)
    {
        _commandInterruptPending = asserted;
        UpdateCommandInterrupt();
    }

    private static void UpdateCommandInterrupt() => Bus.SetCommandInterrupt(
        _commandInterruptPending && (_deviceControl & InterruptDisableMask) == 0 && (_driveSelect & SlaveSelectMask) == 0);

    private static void RejectSpiParameter()
    {
        SenseKey = SenseIllegalRequest;
        SenseAsc = SenseInvalidField;
        SenseAscq = 0;
        _status.Check = 1;
        SetState(DriveState.ProcessPacketDone);
    }

    internal static bool IsTrayOpening => _openRequested;

    private static void ProcessSpiOpen()
    {
        _scanStep = 0;
        _openRequested = true;
        _cdda.Status = CddaStatus.NoInfo;
        InvalidateCddaSector();
        _sectorNumber.Status = GD_BUSY;
        _status.Dsc = 0;
        SetState(DriveState.ProcessPacketDone);
    }

    private static void ProcessSpiScan(byte* packet)
    {
        if (_cdda.Status is not (CddaStatus.Playing or CddaStatus.Paused) ||
            _sectorNumber.Status is not (GD_PLAY or GD_PAUSE or GD_SCAN))
        {
            RejectSpiParameter();
            return;
        }
        int speed = packet[3] switch { <= 2 => 2, <= 5 => 5, <= 9 => 9, _ => 16 };
        _scanStep = (packet[2] & 1) == 0 ? speed : -speed;
        _cdda.Status = CddaStatus.Playing;
        _sectorNumber.Status = GD_SCAN;
        _status.Dsc = 1;
        SetState(DriveState.ProcessPacketDone);
    }
}
