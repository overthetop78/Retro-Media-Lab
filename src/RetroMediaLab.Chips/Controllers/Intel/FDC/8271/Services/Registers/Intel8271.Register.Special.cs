using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    private void Specify()
    {
        // Ces trois destinations sont les seules documentées par Intel (initialisation et mauvais tracks).
        var first = _parameters[0];
        if (first is not (Intel8271Constants.StepRate or Intel8271Constants.BadTrack00 or Intel8271Constants.BadTrack10)) return;
        for (var index = 1; index < 4; index++) WriteSpecial((byte)(first + index - 1), _parameters[index]);
    }

    private byte ReadSpecial(byte address) => (address & Intel8271Constants.SpecialRegisterMask) switch
    {
        Intel8271Constants.Track0 => _tracks[0],
        Intel8271Constants.Track1 => _tracks[1],
        Intel8271Constants.Mode => _mode,
        Intel8271Constants.DriveOutput => _driveOutput,
        Intel8271Constants.DriveInput => DriveInputs(),
        Intel8271Constants.ScanSector => (byte)_sector,
        var register => _special[register]
    };

    private void WriteSpecial(byte address, byte value)
    {
        var register = address & Intel8271Constants.SpecialRegisterMask;
        _special[register] = value;
        switch (register)
        {
            case Intel8271Constants.Track0: _tracks[0] = value; break;
            case Intel8271Constants.Track1: _tracks[1] = value; break;
            case Intel8271Constants.Mode:
                _mode = (byte)(value | Intel8271Constants.ModeFixed);
                _special[register] = _mode;
                break;
            case Intel8271Constants.DriveOutput:
                SetDriveOutput(value);
                break;
            case Intel8271Constants.StepRate:
            case Intel8271Constants.SettleTime:
            case Intel8271Constants.LoadUnload:
                UpdateTiming();
                break;
        }
    }
}
