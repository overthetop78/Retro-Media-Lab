using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    // null raccorde la broche au lecteur sectoriel emprunté ; une valeur fournit un signal externe explicite.
    private readonly bool?[] _readyInputs = new bool?[Intel8271Constants.DriveCount];
    private readonly bool?[] _protectInputs = new bool?[Intel8271Constants.DriveCount];
    private readonly bool?[] _trackZeroInputs = new bool?[Intel8271Constants.DriveCount];
    private readonly bool?[] _indexInputs = new bool?[Intel8271Constants.DriveCount];
    private readonly bool[] _faultInputs = new bool[Intel8271Constants.DriveCount];
    private readonly bool[] _notReadyLatched = new bool[Intel8271Constants.DriveCount];

    public void SetReady(int drive, bool? ready)
    {
        ValidateDrive(drive);
        _readyInputs[drive] = ready;
        if (!Ready(drive))
        {
            _notReadyLatched[drive] = true;
            if (Active && drive == _drive) Complete(Intel8271Constants.NotReady);
        }
        PublishClockEvent();
    }

    public void SetWriteProtected(int drive, bool? writeProtected)
    {
        ValidateDrive(drive);
        _protectInputs[drive] = writeProtected;
        if (Active && drive == _drive && IsWriteCommand && WriteProtected()) Complete(Intel8271Constants.WriteProtected);
        PublishClockEvent();
    }

    public void SetWriteFault(int drive, bool fault)
    {
        ValidateDrive(drive);
        _faultInputs[drive] = fault;
        if (Active && drive == _drive && fault) Faulted();
        PublishClockEvent();
    }

    public void SetTrackZero(int drive, bool? atTrackZero)
    {
        ValidateDrive(drive);
        _trackZeroInputs[drive] = atTrackZero;
    }

    public void SetIndex(int drive, bool? asserted)
    {
        ValidateDrive(drive);
        var previous = _indexInputs[drive];
        _indexInputs[drive] = asserted;
        if (asserted == true && previous != true && drive == _drive) OnIndexPulse();
        PublishClockEvent();
    }
}
