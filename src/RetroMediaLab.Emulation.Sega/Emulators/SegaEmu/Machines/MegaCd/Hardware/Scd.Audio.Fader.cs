namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;

internal sealed partial class Scd
{
    private void WriteDriveFader(uint data)
    {
        unchecked
        {
            if (HardwareType == LinearFaderHardwareType)
            {
                data = (data >> FaderCommandShift) & FaderInputMaximum;
                _cdd.Fader.Span[1] = (ushort)(FaderOutputScale * data / FaderInputMaximum);
            }
            else if (HardwareType == ReversedFaderHardwareType)
            {
                data >>= FaderCommandShift;
                if ((data & FaderIgnoredCommandBit) != 0)
                    return;
                data = ((((data * FaderReverseMultiplyLow) & FaderReverseMaskLow) |
                         ((data * FaderReverseMultiplyHigh) & FaderReverseMaskHigh)) *
                        FaderReverseCollectMultiplier >> FaderReverseCollectShift) & FaderInputMaximum;
                _cdd.Fader.Span[1] = (ushort)(FaderOutputScale * (FaderInputMaximum - data) / FaderInputMaximum);
            }
            else
            {
                _cdd.Fader.Span[1] = (ushort)(data >> DirectFaderShift);
            }
        }
    }
}
