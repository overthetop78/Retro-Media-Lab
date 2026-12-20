using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using WritePhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271WritePhase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private WritePhase _writePhase;
    private int _writeGapBits;
    private bool _writeData;
    private readonly int _writeGateDelayCycles;
    private bool _writeStopping;
    private bool _writeFinishRequested;
    private bool _writeFinishingFormat;

    public bool WriteData => _writeData;
    /// <summary>Fronts numériques de Write Data, y compris plusieurs fronts pendant un Tick du propriétaire plus lent.</summary>
    public event Action<bool>? WriteDataChanged;

    private void SetWriteData(bool value)
    {
        if (_writeData == value)
            return;

        _writeData = value;
        NotifyWriteDataChanged();
    }

    private void ResetSerialWrite()
    {
        _writePhase = WritePhase.Inactive;
        _writeLatchFull = false;
        _writeHalfBit = Intel8271Constants.FmBitsPerWord;
        _writeHalfDelay = _writeGapBits = _writeRun = _writeFieldOffset = 0;
        _writeFraction = 0;
        _writePulseAge = -1;
        _writeStopping = _writeFinishRequested = _writeFinishingFormat = false;
        SetWriteData(false);
    }
}
