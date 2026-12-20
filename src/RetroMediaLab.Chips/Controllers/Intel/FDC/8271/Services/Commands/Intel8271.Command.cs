using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private void Command(byte value)
    {
        if ((_status & Intel8271Constants.Busy) != 0) return;
        AcceptCommand(value);
    }

    private void AcceptCommand(byte value)
    {
        unchecked { _sequencerGeneration++; }

        _seekRetryCount = 0;
        _command = (byte)(value & Intel8271Constants.CommandMask); SetActiveDrive((value & Intel8271Constants.Drive1Select) != 0 ? 1 : 0);
        Array.Clear(_parameters); _parameterCount = 0; _awaitingData = _dataRequest = false; SetStatus(Intel8271Constants.Busy); _deletedResult = 0;
        _requiredParameters = _command switch
        {
            Intel8271Constants.DriveStatus => 0,
            Intel8271Constants.Seek or Intel8271Constants.ReadSpecial => 1,
            Intel8271Constants.ReadSingle or Intel8271Constants.ReadIncludingDeletedSingle or Intel8271Constants.WriteSingle or Intel8271Constants.WriteDeletedSingle or Intel8271Constants.VerifySingle or Intel8271Constants.WriteSpecial => 2,
            Intel8271Constants.ReadMultiple or Intel8271Constants.ReadIncludingDeletedMultiple or Intel8271Constants.WriteMultiple or Intel8271Constants.WriteDeletedMultiple or Intel8271Constants.VerifyMultiple or Intel8271Constants.ReadId => 3,
            Intel8271Constants.Specify => 4,
            Intel8271Constants.Format or Intel8271Constants.ScanData or Intel8271Constants.ScanIncludingDeleted => 5,
            _ => -1
        };
        if (_requiredParameters < 0) Complete(Intel8271Constants.NotFound);
        else if (_requiredParameters == 0) BeginCommand();
    }
    private readonly byte[] _parameters = new byte[Intel8271Constants.ParameterCapacity];
    private byte _command;
    private int _parameterCount;
    private int _requiredParameters;
}
