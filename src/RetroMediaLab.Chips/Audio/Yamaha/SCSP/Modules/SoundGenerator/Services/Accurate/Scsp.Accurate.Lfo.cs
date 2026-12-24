namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Accurate
    {
        private byte GetAmplitudeLfo(Slot slot)
        {
            unchecked
            {
                byte value = slot.ALFOWaveform switch
                {
                    LfoWaveform.Saw => (byte)(slot.LFOCounter & ~1),
                    LfoWaveform.Square => (byte)(((sbyte)slot.LFOCounter >> 7) & ~1),
                    LfoWaveform.Triangle => (byte)((slot.LFOCounter ^ ((sbyte)slot.LFOCounter >> 7)) << 1),
                    LfoWaveform.Noise => (byte)(_lfsr & ~1u),
                    _ => (byte)(slot.LFOCounter & ~1)
                };
                value >>= LfoModulationMaximum - slot.ALFOModLevel;
                return value;
            }
        }

        private int GetPitchLfo(Slot slot)
        {
            unchecked
            {
                int value = slot.PLFOWaveform switch
                {
                    LfoWaveform.Saw => (sbyte)(slot.LFOCounter & ~1),
                    LfoWaveform.Square => (sbyte)((slot.LFOCounter & 0x80) != 0 ? 0x80 : 0x7E),
                    LfoWaveform.Triangle => (sbyte)(((slot.LFOCounter & 63) ^ ((slot.LFOCounter & 64) != 0 ? 63 : 0) ^ ((slot.LFOCounter & 128) != 0 ? 127 : 0)) << 1),
                    LfoWaveform.Noise => (sbyte)(_lfsr & ~1u),
                    _ => (sbyte)(slot.LFOCounter & ~1)
                };
                value >>= LfoModulationMaximum - slot.PLFOModLevel;
                return ((LfoPitchGainBase ^ (slot.FreqNum >> 4)) * value) >> LfoPitchGainShift;
            }
        }

        private static void RunLfo(Slot slot)
        {
            unchecked
            {
                slot.LFOTimeCounter--;
                if (slot.LFOTimeCounter == 0)
                {
                    slot.LFOCounter++;
                    slot.LFOTimeCounter = (ushort)((((LfoPeriodBase - (slot.LFOFreq & 3)) << LfoPeriodShift) >> (slot.LFOFreq >> 2)) - LfoPeriodOffset);
                }
                if (slot.LFOReset) slot.LFOCounter = 0;
            }
        }
    }
}
