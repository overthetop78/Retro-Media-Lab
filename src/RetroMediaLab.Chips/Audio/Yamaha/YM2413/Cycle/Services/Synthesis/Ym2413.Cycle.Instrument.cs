
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private void PrepareEnvelopeParameters(State chip)
        {
            unchecked
            {
                byte instrument = default;
                uint operatorIndex = (((chip.cycles + 1u) / 3u) & 1u);
                uint instrumentIndex = 0u;
                uint channel = ChannelOffsetTable[(int)(chip.cycles)];
                Patch patch;
                instrument = chip.inst[(int)(channel)];
                if ((unchecked((int)(instrument)) > 0))
                {
                    instrumentIndex = unchecked((uint)(((0 + unchecked((int)(instrument))) - 1)));
                }
                if ((chip.rm_select < RhythmInstrumentCount))
                {
                    instrumentIndex = (MelodicInstrumentCount + chip.rm_select);
                }
                if (((chip.rm_select < RhythmInstrumentCount) || (unchecked((int)(instrument)) > 0)))
                {
                    patch = chip.patchrom[(int)instrumentIndex];
                }
                else
                {
                    patch = chip.patch;
                }
                if (((chip.rm_select == 1u) || (chip.rm_select == 2u)))
                {
                    chip.c_tl = unchecked((byte)((unchecked((int)(chip.inst[(int)(channel)])) << 2)));
                }
                else if ((operatorIndex == 1u))
                {
                    chip.c_tl = unchecked((byte)((unchecked((int)(chip.vol[(int)(channel)])) << 2)));
                }
                else
                {
                    chip.c_tl = patch.tl;
                }
                chip.c_adrr[0] = patch.ar[(int)(operatorIndex)];
                chip.c_adrr[1] = patch.dr[(int)(operatorIndex)];
                chip.c_adrr[2] = patch.rr[(int)(operatorIndex)];
                chip.c_et = patch.et[(int)(operatorIndex)];
                chip.c_ksr = patch.ksr[(int)(operatorIndex)];
                chip.c_ksl = patch.ksl[(int)(operatorIndex)];
                chip.c_ksr_freq = unchecked((byte)(((unchecked((int)(chip.block[(int)(channel)])) << 1) | (unchecked((int)(chip.fnum[(int)(channel)])) >> 8))));
                chip.c_ksl_freq = unchecked((byte)((unchecked((int)(chip.fnum[(int)(channel)])) >> 5)));
                chip.c_ksl_block = chip.block[(int)(channel)];
            }
        }
        private void PrepareOperatorParameters(State chip)
        {
            unchecked
            {
                byte instrument = default;
                uint operatorIndex = (((chip.cycles + 1u) / 3u) & 1u);
                uint instrumentIndex = 0u;
                Patch patch;
                instrument = chip.inst[(int)(ChannelOffsetTable[(int)(chip.cycles)])];
                if ((unchecked((int)(instrument)) > 0))
                {
                    instrumentIndex = unchecked((uint)(((0 + unchecked((int)(instrument))) - 1)));
                }
                if ((chip.rm_select < RhythmInstrumentCount))
                {
                    instrumentIndex = (MelodicInstrumentCount + chip.rm_select);
                }
                if (((chip.rm_select < RhythmInstrumentCount) || (unchecked((int)(instrument)) > 0)))
                {
                    patch = chip.patchrom[(int)instrumentIndex];
                }
                else
                {
                    patch = chip.patch;
                }
                chip.c_fnum = chip.fnum[(int)(ChannelOffsetTable[(int)(chip.cycles)])];
                chip.c_block = unchecked((ushort)(chip.block[(int)(ChannelOffsetTable[(int)(chip.cycles)])]));
                chip.c_multi = patch.multi[(int)(operatorIndex)];
                chip.c_sl = patch.sl[(int)(operatorIndex)];
                chip.c_fb = patch.fb;
                chip.c_vib = patch.vib[(int)(operatorIndex)];
                chip.c_am = patch.am[(int)(operatorIndex)];
                chip.c_dc <<= 1;
                chip.c_dm <<= 1;
                chip.c_dc |= patch.dc;
                chip.c_dm |= patch.dm;
            }
        }
    }
}
