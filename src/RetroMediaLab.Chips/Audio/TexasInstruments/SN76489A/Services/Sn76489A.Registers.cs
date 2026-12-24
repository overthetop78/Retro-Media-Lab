
namespace RetroMediaLab.Chips.Audio.TexasInstruments.SN76489A.Services;

public sealed partial class Sn76489A
{
    /// <summary>Accepte un octet du bus lorsque le câblage propriétaire valide une écriture.</summary>
    public void Write(byte value)
    {
        ValidateReadyAssertion();
        _directTransfer = true;
        _waitingForWrite = false;
        _transferClocks = TransferClocks;
        ApplyData(value);
        ResolveReady();
        UpdateOutput();
        PublishReady();
        PublishReadyDeadline();
    }

    private void ApplyData(byte value)
    {
        var latch = (value & LatchFlag) != 0;
        if (latch)
            _selected = (value >> RegisterShift) & RegisterMask;
        var channel = _selected >> ChannelShift;
        if ((_selected & AttenuationRegisterFlag) != 0)
            _amplitudes[channel] = AmplitudeTable[value & LowDataMask];
        else if (channel == NoiseChannel)
        {
            _noise = value & NoiseControlMask;
            _shift = NoiseSeed;
            UpdateNoisePeriod();
        }
        else
        {
            _periods[channel] = latch
                ? (_periods[channel] & HighPeriodMask) | (value & LowDataMask)
                : (_periods[channel] & LowDataMask)
                    | ((value & HighDataMask) << PeriodDataShift);
            if (channel == ToneChannels - 1
                && (_noise & NoiseRateMask) == NoiseToneRate)
                UpdateNoisePeriod();
        }
    }

}
