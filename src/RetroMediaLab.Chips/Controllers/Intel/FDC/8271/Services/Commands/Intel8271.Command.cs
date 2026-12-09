using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private void Command(byte value)
    {
        if ((_status & C.Busy) != 0) return;
        AcceptCommand(value);
    }

    private void AcceptCommand(byte value)
    {
        unchecked { _sequencerGeneration++; }

        _seekRetryCount = 0;
        _command = (byte)(value & C.CommandMask); SetActiveDrive((value & C.Drive1Select) != 0 ? 1 : 0);
        Array.Clear(_parameters); _parameterCount = 0; _awaitingData = _dataRequest = false; SetStatus(C.Busy); _deletedResult = 0;
        _requiredParameters = _command switch
        {
            C.DriveStatus => 0,
            C.Seek or C.ReadSpecial => 1,
            C.ReadSingle or C.ReadIncludingDeletedSingle or C.WriteSingle or C.WriteDeletedSingle or C.VerifySingle or C.WriteSpecial => 2,
            C.ReadMultiple or C.ReadIncludingDeletedMultiple or C.WriteMultiple or C.WriteDeletedMultiple or C.VerifyMultiple or C.ReadId => 3,
            C.Specify => 4,
            C.Format or C.ScanData or C.ScanIncludingDeleted => 5,
            _ => -1
        };
        if (_requiredParameters < 0) Complete(C.NotFound);
        else if (_requiredParameters == 0) BeginCommand();
    }
    private readonly byte[] _parameters = new byte[C.ParameterCapacity];
    private byte _command;
    private int _parameterCount;
    private int _requiredParameters;
}
