using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    private void Specify()
    {
        // Ces trois destinations sont les seules documentées par Intel (initialisation et mauvais tracks).
        var first = _parameters[0];
        if (first is not (C.StepRate or C.BadTrack00 or C.BadTrack10)) return;
        for (var index = 1; index < 4; index++) WriteSpecial((byte)(first + index - 1), _parameters[index]);
    }

    private byte ReadSpecial(byte address) => (address & C.SpecialRegisterMask) switch
    {
        C.Track0 => _tracks[0],
        C.Track1 => _tracks[1],
        C.Mode => _mode,
        C.DriveOutput => _driveOutput,
        C.DriveInput => DriveInputs(),
        C.ScanSector => (byte)_sector,
        var register => _special[register]
    };

    private void WriteSpecial(byte address, byte value)
    {
        var register = address & C.SpecialRegisterMask;
        _special[register] = value;
        switch (register)
        {
            case C.Track0: _tracks[0] = value; break;
            case C.Track1: _tracks[1] = value; break;
            case C.Mode:
                _mode = (byte)(value | C.ModeFixed);
                _special[register] = _mode;
                break;
            case C.DriveOutput:
                SetDriveOutput(value);
                break;
            case C.StepRate:
            case C.SettleTime:
            case C.LoadUnload:
                UpdateTiming();
                break;
        }
    }
}
