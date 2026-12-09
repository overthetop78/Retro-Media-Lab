using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    private void CompareScanByte(byte key)
    {
        var value = _buffer[_offset++];
        if (key != C.ScanWildcard)
        {
            var type = _parameters[3] >> C.ScanTypeShift;
            _scanMatches &= type switch { 0 => value == key, 1 => value >= key, 2 => value <= key, _ => false };
            _scanEqual &= value == key;
        }
        UpdateScanCount();
        if (++_scanFieldOffset != (_parameters[4] == 0 ? 256 : _parameters[4])) return;
        if (_scanMatches)
        {
            _scanResult = _scanEqual ? C.ScanEqual : C.ScanNotEqual;
            // Le verdict est rendu après le reste du secteur et son CRC, sans nouveau DMA pour les octets restants.
            SetPhase(Phase.ScanTail);
        }
        _scanFieldOffset = 0;
        _scanMatches = _scanEqual = true;
    }
}
