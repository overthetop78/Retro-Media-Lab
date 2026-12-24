
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private int op_calc(uint phase, uint env, uint pm, uint opmask)
    {
        unchecked
        {
            uint p = ((env << EnvelopeAttenuationShift) + SineWaveformTable[(int)((((phase >> WaveformPhaseShift) + (pm >> 1)) & WaveformIndexMask))]);
            if ((p >= TotalLevelTableLength)) return 0;
            return unchecked((int)((unchecked((uint)(TotalLevelTable[(int)(p)])) & opmask)));
        }
    }
    private int op_calc1(uint phase, uint env, uint pm, uint opmask)
    {
        unchecked
        {
            uint p = ((env << EnvelopeAttenuationShift) + SineWaveformTable[(int)((((phase >> WaveformPhaseShift) + pm) & WaveformIndexMask))]);
            if ((p >= TotalLevelTableLength)) return 0;
            return unchecked((int)((unchecked((uint)(TotalLevelTable[(int)(p)])) & opmask)));
        }
    }
}
