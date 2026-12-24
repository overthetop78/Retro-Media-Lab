namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN76489A.Services;

public sealed partial class Sn76489A
{
    /// <summary>État relâché de READY (collecteur ouvert) ; false représente le niveau bas.</summary>
    public bool Ready => _readyOutput;



    public Action<bool>? ReadyChanged { get; set; }
    public Action<long?>? NextEventNanosecondsChanged { get; set; }
    public long InputClockCount => _inputClockCount;
    public long TimeNanoseconds { get; private set; }
    public long? NextEventNanoseconds => NextReadyEvent;
    private bool ReadyTarget => (!_waitingForWrite && _transferClocks == 0) || (!_chipSelected && !_directTransfer);

    /// <summary>Niveaux du bus : true signifie CE/WE actifs (broches basses). Le bus reste présenté jusqu'au prochain appel.</summary>
    /// <remarks>Les registres capturent le bus à l'horloge interne, même sans nouveau front de WE.
    /// La carte conserve la responsabilité de la stabilité des données pendant le transfert.</remarks>
    public void SetBus(byte value, bool chipSelected, bool writeEnabled)
    {
        if (chipSelected && (!_chipSelected || writeEnabled && !_writeEnabled))
        {
            ValidateReadyAssertion();
            _waitingForWrite = !writeEnabled;
            _transferClocks = writeEnabled ? TransferClocks : 0;
        }
        if (!chipSelected) _waitingForWrite = false;
        _directTransfer = false;
        _busData = value;
        _chipSelected = chipSelected;
        _writeEnabled = writeEnabled;
        ResolveReady();
        PublishReady();
        PublishReadyDeadline();
    }

    public void SetBus(long timeNanoseconds, byte value, bool chipSelected, bool writeEnabled)
    {
        AdvanceTo(timeNanoseconds);
        SetBus(value, chipSelected, writeEnabled);
    }

    public void ReceiveClock(long timeNanoseconds, bool high)
    {
        if (_hasClockSource)
        {
            if (_advancingClockSource)
            {
                if (timeNanoseconds == TimeNanoseconds && high == _clockHigh) return;
                throw new InvalidOperationException();
            }
            AdvancePeriodicClockTo(timeNanoseconds, false);
            if (high && high != _clockHigh) _ = checked(_inputClockCount + 1);
            DetachClockSource();
        }
        AdvanceTo(timeNanoseconds);
        if (_clockHigh == high) return;
        if (_publishing) throw new InvalidOperationException();
        if (high) _ = checked(_inputClockCount + 1);
        _clockHigh = high;
        if (high) Tick();
    }

    public void AdvanceTo(long timeNanoseconds)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(timeNanoseconds, TimeNanoseconds);
        if (_publishing && timeNanoseconds != TimeNanoseconds)
            throw new InvalidOperationException();
        if (_hasClockSource && !_advancingClockSource)
        {
            AdvancePeriodicClockTo(timeNanoseconds, true);
            return;
        }
        while (_readyDue is { } due && due <= timeNanoseconds)
        {
            TimeNanoseconds = due;
            _readyDue = null;
            _readyOutput = ReadyTarget;
            PublishReady();
            PublishReadyDeadline();
        }
        TimeNanoseconds = timeNanoseconds;
    }

    private void ValidateReadyAssertion()
    {
        if (_readyOutput && _readyDue is null && _readyAssertDelay != 0)
            _ = checked(TimeNanoseconds + _readyAssertDelay);
    }

    private void ResolveReady()
    {
        if (ReadyTarget)
        {
            _readyDue = null;
            _readyOutput = true;
        }
        else if (_readyOutput && _readyDue is null)
        {
            if (_readyAssertDelay == 0) _readyOutput = false;
            else _readyDue = checked(TimeNanoseconds + _readyAssertDelay);
        }
    }

    private void PublishReady()
    {
        if (_publishedReadyOutput == _readyOutput) return;
        _publishedReadyOutput = _readyOutput;
        if (ReadyChanged is not { } listener) return;
        bool wasPublishing = _publishing;
        _publishing = true;
        try { listener(_readyOutput); }
        finally { _publishing = wasPublishing; }
    }

    private void PublishReadyDeadline()
    {
        long? next = NextReadyEvent;
        if (_announcedReadyDue == next) return;
        _announcedReadyDue = next;
        bool wasPublishing = _publishing;
        _publishing = true;
        try { NextEventNanosecondsChanged?.Invoke(next); }
        finally { _publishing = wasPublishing; }
    }
}
