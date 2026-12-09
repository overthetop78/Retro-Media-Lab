using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private bool _scanMatches;
    private bool _scanEqual;
    private int _scanFieldOffset;
    private byte _scanResult;

    private void BeginScan()
    {
        _scanResult = 0;
        _scanFieldOffset = 0;
        _special[C.ScanCountLow] = _special[C.ScanCountHigh] = 0;
    }

    private void ResetScanSector()
    {
        _scanMatches = _scanEqual = true;
        _scanFieldOffset = 0;
        UpdateScanCount();
    }

    private void UpdateScanCount()
    {
        var remaining = _sectorSize - _offset;
        _special[C.ScanCountHigh] = (byte)((remaining - 1) / C.MinimumSectorSize);
        _special[C.ScanCountLow] = (byte)(remaining == 0 ? 0 : (remaining - 1) % C.MinimumSectorSize + 1);
    }
}
