using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;
using Phase = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums.Wd177xPhase;
using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

public sealed partial class Wd177x
{
    public bool DoubleDensity
    {
        get => _reader.DoubleDensity;
        set
        {
            if (_reader.DoubleDensity == value) return;
            _reader.DoubleDensity = value;
            _writer.DoubleDensity = value;
            PublishDriveSignals();
        }
    }
    /// <summary>Niveaux normalisés actifs des entrées du lecteur ; CLK est avancé par Tick/Advance.</summary>
    public void SetReadData(bool active) => _readData = active;
    public void SetTrackZero(bool active) => _trackZero = active;
    public void SetWriteProtected(bool active)
    {
        _writeProtected = active;

        if (!active || _reset)
            return;

        if (_phase >= Phase.SearchId && CommandWrites)
            Complete(Wd177xConstants.WriteProtected);
    }
    public void SetReset(bool active)
    {
        if (active && !_reset) Reset();
        _reset = active;
    }
    public void SetIndex(bool active)
    {
        var rising = active && !_index;
        _index = active;
        if (!rising || _reset) return;
        if (_forceIndex) SetInterrupts(true, _drq);
        if (_motor && ++_motorIndexes >= Wd177xConstants.SpinUpIndexes) _spinComplete = true;
        if (_phase == Phase.Idle)
        {
            if (_motor && ++_idleIndexes >= Wd177xConstants.MotorOffIndexes)
            {
                _motor = false;
                PublishDriveSignals();
            }
            return;
        }
        if (_phase == Phase.SpinUp)
        {
            if (++_spinIndexes == Wd177xConstants.SpinUpIndexes) Dispatch();
            return;
        }
        if (_phase == Phase.WaitReadTrack) { _reader.Reset(readTrack: true); _phase = Phase.ReadTrack; return; }
        if (_phase == Phase.ReadTrack) { Complete(); return; }
        if (_phase == Phase.WaitWriteTrack)
        {
            _writer.SetGate(true);
            _phase = Phase.WriteTrack;
            QueueWriteWord();
            PublishDriveSignals();
            return;
        }
        if (_phase == Phase.WriteTrack) { Complete(); return; }
        if (_phase is Phase.SearchId or Phase.ReadId or Phase.SearchData)
            if (++_searchIndexes >= (_verify ? Wd177xConstants.VerifyIndexes : Wd177xConstants.SearchIndexes)) Complete(Wd177xConstants.NotFound);
    }
}
