using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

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
        _special[Intel8271Constants.ScanCountLow] = _special[Intel8271Constants.ScanCountHigh] = 0;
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
        _special[Intel8271Constants.ScanCountHigh] = (byte)((remaining - 1) / Intel8271Constants.MinimumSectorSize);
        _special[Intel8271Constants.ScanCountLow] = (byte)(remaining == 0 ? 0 : (remaining - 1) % Intel8271Constants.MinimumSectorSize + 1);
    }
}
