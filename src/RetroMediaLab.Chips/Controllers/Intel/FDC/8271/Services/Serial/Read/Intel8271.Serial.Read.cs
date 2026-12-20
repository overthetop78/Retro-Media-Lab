using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;
using SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private SerialPhase _serialPhase;
    private bool _readDataLevel;
    private bool _clockWindow;
    private bool _phaseLockedSeparator;
    private bool _previousPulseWasClock;
    private bool _readPulseSeen;
    private bool _separatorSynchronized;
    private bool _ploClockLevel;
    private long _readPulseGap;
    private int _readFullCellRun;
    private bool _clockPulse;
    private bool _dataPulse;
    private bool _serialClockStarted;
    private long _serialFraction;
    private byte _serialDataShift;
    private byte _serialClockShift;
    private int _serialBits;
    private int _serialZeroBits;
    private bool _serialSyncArmed;
    private bool _inSync;
    private readonly byte[] _serialHeader = new byte[Intel8271Constants.FormatIdSize];
    private int _serialFieldOffset;
    private int _serialCrc;
    private int _serialPayloadOffset;
    private bool _serialSkipData;
    private int _serialIndexCount;
    private int _serialRequestTicks;
    private int _seekRetryCount;

    public bool InSync => _inSync;
    private bool SerialReading => _serialPhase != SerialPhase.Inactive;

    /// <summary>Niveau Data Window échantillonné au front Unseparated Data : intervalle entier en single-shot, phase en PLO.</summary>
    public void SetDataWindow(bool high) => _clockWindow = high;

    /// <summary>Niveau de la broche PLO/SS : vrai sélectionne le séparateur à verrouillage de phase.</summary>
    public void SetPhaseLockedSeparator(bool enabled)
    {
        if (_phaseLockedSeparator == enabled) return;
        _phaseLockedSeparator = enabled;
        _separatorSynchronized = _readPulseSeen = false;
    }

    private void ResetSerialRead()
    {
        ResetSerialWrite();
        _serialPhase = SerialPhase.Inactive;
        _serialClockStarted = _clockPulse = _dataPulse = _inSync = false;
        _serialFraction = 0;
        _serialBits = _serialZeroBits = _serialFieldOffset = _serialPayloadOffset = _serialIndexCount = _serialRequestTicks = 0;
        _serialDataShift = _serialClockShift = 0;
        _serialSyncArmed = false;
        _previousPulseWasClock = _readPulseSeen = _separatorSynchronized = false;
        _readPulseGap = 0;
        _readFullCellRun = 0;
    }

    private void StopSerialRead()
    {
        ResetSerialWrite();
        _serialPhase = SerialPhase.Inactive;
        _inSync = false;
        _serialRequestTicks = 0;
    }

    private void StartSerialRead()
    {
        ResetSerialRead();
        _serialPhase = _command == Intel8271Constants.ReadId ? SerialPhase.WaitIndex : SerialPhase.SearchId;
        SetPhase(IsWriteCommand ? Phase.Write : _command is Intel8271Constants.VerifySingle or Intel8271Constants.VerifyMultiple ? Phase.Verify : Phase.Read);
        _buffer = [];
    }
}
