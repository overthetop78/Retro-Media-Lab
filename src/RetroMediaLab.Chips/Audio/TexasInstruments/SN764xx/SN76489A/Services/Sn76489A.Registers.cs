using RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Constants;
using RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Interfaces;

namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN764xx.SN76489A.Services;

public sealed partial class Sn76489A
{
    /// <summary>Accepte un octet du bus lorsque le câblage propriétaire valide une écriture.</summary>
    public void Write(byte value)
    {
        ValidateReadyAssertion();
        _directTransfer = true;
        _waitingForWrite = false;
        _transferClocks = Sn76489AConstants.TransferClocks;
        ApplyData(value);
        ResolveReady();
        UpdateOutput();
        PublishReady();
        PublishReadyDeadline();
    }

    private void ApplyData(byte value)
    {
        var latch = (value & Sn76489AConstants.LatchFlag) != 0;
        if (latch)
            _selected = (value >> Sn76489AConstants.RegisterShift) & Sn76489AConstants.RegisterMask;
        var channel = _selected >> Sn76489AConstants.ChannelShift;
        if ((_selected & Sn76489AConstants.AttenuationRegisterFlag) != 0)
            _amplitudes[channel] = Sn76489AConstants.Amplitudes[value & Sn76489AConstants.LowDataMask];
        else if (channel == Sn76489AConstants.NoiseChannel)
        {
            _noise = value & Sn76489AConstants.NoiseControlMask;
            _shift = Sn76489AConstants.NoiseSeed;
            UpdateNoisePeriod();
        }
        else
        {
            _periods[channel] = latch
                ? (_periods[channel] & Sn76489AConstants.HighPeriodMask) | (value & Sn76489AConstants.LowDataMask)
                : (_periods[channel] & Sn76489AConstants.LowDataMask)
                    | ((value & Sn76489AConstants.HighDataMask) << Sn76489AConstants.PeriodDataShift);
            if (channel == Sn76489AConstants.ToneChannels - 1
                && (_noise & Sn76489AConstants.NoiseRateMask) == Sn76489AConstants.NoiseToneRate)
                UpdateNoisePeriod();
        }
    }

    /// <summary>Niveaux du bus : true signifie CE/WE actifs (broches basses). Le bus reste présenté jusqu'au prochain appel.</summary>
    /// <remarks>Les registres capturent le bus à l'horloge interne, même sans nouveau front de WE.
    /// La carte conserve la responsabilité de la stabilité des données pendant le transfert.</remarks>
    public void SetBus(byte value, bool chipSelected, bool writeEnabled)
    {
        if (chipSelected && (!_chipSelected || writeEnabled && !_writeEnabled))
        {
            ValidateReadyAssertion();
            _waitingForWrite = !writeEnabled;
            _transferClocks = writeEnabled ? Sn76489AConstants.TransferClocks : 0;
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

}
