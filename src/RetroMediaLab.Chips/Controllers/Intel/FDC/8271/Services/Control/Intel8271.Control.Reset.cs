using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private bool _resetAsserted;
    public bool ResetAsserted => _resetAsserted;

    /// <summary>Réinitialise le contrôleur sans modifier les niveaux externes fournis par la carte.</summary>
    public void Reset()
    {
        _resetAsserted = false;
        ResetSerialRead();
        _result = _data = _command = 0;
        SetStatus(0);
        PublishDriveControl(0);
        ResetBus();
        _mode = C.ModeFixed;
        _dataRequest = false;
        Array.Clear(_special);
        _special[C.Mode] = _mode;
        _special[C.StepRate] = C.DefaultStepRate;
        _special[C.SettleTime] = C.DefaultSettleTime;
        _special[C.LoadUnload] = C.DefaultLoadUnload;
        _special[C.BadTrack00] = _special[C.BadTrack01] = _special[C.BadTrack10] = _special[C.BadTrack11] = byte.MaxValue;
        _parameterCount = _requiredParameters = _sector = _remaining = _offset = _delay = 0;
        SetActiveDrive(0);
        _seekRemaining = 0;
        _externalCount = false;
        Array.Clear(_notReadyLatched);
        UpdateTiming();
        Array.Clear(_tracks); Array.Clear(_parameters); _buffer = []; _awaitingData = false; SetPhase(Phase.Idle);
        PublishClockEvent();
    }
    /// <summary>RESET reste actif jusqu’à sa libération. Reset() est la commodité de réinitialisation du propriétaire.</summary>
    public void SetReset(bool asserted)
    {
        if (asserted && !_resetAsserted) Reset();
        _resetAsserted = asserted;
        PublishClockEvent();
    }
}
