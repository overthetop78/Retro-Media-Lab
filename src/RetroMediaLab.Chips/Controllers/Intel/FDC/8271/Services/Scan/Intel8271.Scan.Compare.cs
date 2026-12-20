using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    private void CompareScanByte(
        byte diskValue, byte key)
    {
        _offset++;

        if (key != Intel8271Constants.ScanWildcard)
        {
            int type =
                _parameters[3] >> Intel8271Constants.ScanTypeShift;

            _scanMatches &= type switch
            {
                0 => diskValue == key,
                1 => diskValue >= key,
                2 => diskValue <= key,
                _ => false
            };

            _scanEqual &= diskValue == key;
        }

        UpdateScanCount();

        int fieldLength = _parameters[4] == 0
            ? 256
            : _parameters[4];

        if (++_scanFieldOffset != fieldLength)
            return;

        bool matches = _scanMatches;
        bool equal = _scanEqual;

        _scanFieldOffset = 0;
        _scanMatches = true;
        _scanEqual = true;

        if (matches)
        {
            _scanResult = equal
                ? Intel8271Constants.ScanEqual
                : Intel8271Constants.ScanNotEqual;

            SetPhase(Phase.ScanTail);
        }
    }
}
