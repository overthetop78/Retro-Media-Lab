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
                    0 => (byte)(slot.LFOCounter & ~1),
                    1 => (byte)(((sbyte)slot.LFOCounter >> 7) & ~1),
                    2 => (byte)((slot.LFOCounter ^ ((sbyte)slot.LFOCounter >> 7)) << 1),
                    3 => (byte)(_lfsr & ~1u),
                    _ => (byte)(slot.LFOCounter & ~1)
                };
                value >>= 7 - slot.ALFOModLevel;
                if (slot.ALFOModLevel == 0) value = 0;
                return value;
            }
        }

        private int GetPitchLfo(Slot slot)
        {
            unchecked
            {
                int value = slot.PLFOWaveform switch
                {
                    0 => (sbyte)(slot.LFOCounter & ~1),
                    1 => (sbyte)((slot.LFOCounter & 0x80) != 0 ? 0x80 : 0x7E),
                    2 => (sbyte)(((slot.LFOCounter & 63) ^ ((slot.LFOCounter & 64) != 0 ? 63 : 0) ^ ((slot.LFOCounter & 128) != 0 ? 127 : 0)) << 1),
                    3 => (sbyte)(_lfsr & ~1u),
                    _ => (sbyte)(slot.LFOCounter & ~1)
                };
                value >>= 7 - slot.PLFOModLevel;
                if (slot.PLFOModLevel == 0) value = 0;
                return ((0x40 ^ (slot.FreqNum >> 4)) * value) >> 6;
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
                    slot.LFOTimeCounter = (ushort)((((8 - (slot.LFOFreq & 3)) << 7) >> (slot.LFOFreq >> 2)) - 4);
                }
                if (slot.LFOReset) slot.LFOCounter = 0;
            }
        }
    }
}
