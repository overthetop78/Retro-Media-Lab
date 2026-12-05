namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaSoundGenerator
{
    private struct AdpcmState
    {
        internal int LastQuant;
        internal int LoopStartQuant;
        internal int LoopStartPreviousSample;
        internal bool InLoop;

        internal void Reset(Channel channel)
        {
            LastQuant = 127;
            LoopStartQuant = 0;
            LoopStartPreviousSample = 0;
            InLoop = false;
            channel.S0 = 0;
        }
    }

    private static int DecodeAdpcm(uint sample, int previous, ref int quant)
    {
        int sign = unchecked((int)(1 - 2 * (sample / 8)));
        uint data = sample & 7;
        int value = (quant * AdpcmScale[data]) >> 3;
        if (value > 0x7fff)
            value = 0x7fff;
        value = sign * value + previous;

        quant = (quant * AdpcmQs[data]) >> 8;
        quant = Math.Clamp(quant, 127, 24576);

        return Math.Clamp(value, -32768, 32767);
    }
}
