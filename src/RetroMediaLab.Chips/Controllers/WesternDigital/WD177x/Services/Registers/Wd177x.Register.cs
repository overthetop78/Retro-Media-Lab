using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

public sealed partial class Wd177x
{
    /// <summary>Accès atomique d'une carte ne détaillant pas les fronts du bus.</summary>
    public byte Read(int register)
    {
        register &= Wd177xConstants.RegisterMask;
        var value = PeekRegister(register);
        AcknowledgeRead(register);
        return value;
    }

    private byte PeekRegister(int register)
    {
        switch (register)
        {
            case Wd177xConstants.StatusCommandRegister:
                var status = (byte)(_errors | (Active ? Wd177xConstants.Busy : 0) | (Motor ? Wd177xConstants.Motor : 0));
                if (_typeOne)
                {
                    if (_trackZero) status |= Wd177xConstants.TrackZeroStatus;
                    if (_index) status |= Wd177xConstants.IndexStatus;
                    if (_spinComplete) status |= Wd177xConstants.SpinUpStatus;
                    if (_writeProtected) status |= Wd177xConstants.WriteProtected;
                }
                else if (_drq) status |= Wd177xConstants.DataRequest;
                return status;
            case Wd177xConstants.TrackRegister: return _track;
            case Wd177xConstants.SectorRegister: return _sector;
            default: return _data;
        }
    }

    private void AcknowledgeRead(int register)
    {
        if (register == Wd177xConstants.StatusCommandRegister)
        {
            if (!_forceImmediate) SetInterrupts(false, _drq);
        }
        else if (register == Wd177xConstants.DataRegister)
        {
            if (_drq && Reading) DataBytesRead++;
            SetInterrupts(_irq, false);
        }
    }

    public void Write(int register, byte value)
    {
        switch (register & Wd177xConstants.RegisterMask)
        {
            case Wd177xConstants.StatusCommandRegister: Command(value); break;
            case Wd177xConstants.TrackRegister: if (!Active) _track = value; break;
            case Wd177xConstants.SectorRegister: if (!Active) _sector = value; break;
            case Wd177xConstants.DataRegister:
                _data = value;
                if (Writing)
                {
                    if (_drq) DataBytesWritten++;
                    _writeLatch = value;
                    _writeLatchFull = true;
                    if (_phase == Enums.Wd177xPhase.WriteTrack) _writer.SetLookAhead(FormatLookAhead(value));
                    else if (_phase == Enums.Wd177xPhase.WriteData && _remaining > 0) _writer.SetLookAhead(value);
                }
                SetInterrupts(_irq, false);
                break;
        }
    }
}
