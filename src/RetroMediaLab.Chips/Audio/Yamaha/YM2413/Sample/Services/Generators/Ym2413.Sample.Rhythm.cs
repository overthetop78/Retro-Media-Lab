using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
public sealed partial class Sample
{
    private void rhythm_calc(ChannelState[] CH, uint noise)
    {
        unchecked
        {
            OperatorState SLOT = default;
            int sampleOutput = default;
            uint env = default;
            int phase_modulation = default;
            SLOT = CH[(int)(6)].SLOT[(int)(0)];
            env = ((unchecked((int)(SLOT.state)) != 0) ? ((unchecked((uint)(SLOT.TLL)) + unchecked((uint)(SLOT.volume))) + (LFO_AM & SLOT.AMmask)) : unchecked((uint)((((11 * 2) * 256) >> 5))));
            sampleOutput = (SLOT.op1_out[(int)(0)] + SLOT.op1_out[(int)(1)]);
            SLOT.op1_out[(int)(0)] = SLOT.op1_out[(int)(1)];
            phase_modulation = SLOT.op1_out[(int)(0)];
            SLOT.op1_out[(int)(1)] = 0;
            if ((env < unchecked((uint)((((11 * 2) * 256) >> 5))))) {
            if ((!(SLOT.fb_shift != 0))) sampleOutput = 0;
            SLOT.op1_out[(int)(1)] = op_calc1(SLOT.phase, env, (sampleOutput << unchecked((int)(SLOT.fb_shift))), SLOT.wavetable);
            }
            SLOT = CH[(int)(6)].SLOT[1];
            env = ((unchecked((int)(SLOT.state)) != 0) ? ((unchecked((uint)(SLOT.TLL)) + unchecked((uint)(SLOT.volume))) + (LFO_AM & SLOT.AMmask)) : unchecked((uint)((((11 * 2) * 256) >> 5))));
            if ((env < unchecked((uint)((((11 * 2) * 256) >> 5))))) output[(int)(1)] += (op_calc(SLOT.phase, env, phase_modulation, SLOT.wavetable)) * _channelVolumes[6] / 100;
            env = ((unchecked((int)(CH[(int)(7)].SLOT[(int)(0)].state)) != 0) ? ((unchecked((uint)(CH[(int)(7)].SLOT[(int)(0)].TLL)) + unchecked((uint)(CH[(int)(7)].SLOT[(int)(0)].volume))) + (LFO_AM & CH[(int)(7)].SLOT[(int)(0)].AMmask)) : unchecked((uint)((((11 * 2) * 256) >> 5))));
            if ((env < unchecked((uint)((((11 * 2) * 256) >> 5))))) {
            byte bit7 = unchecked((byte)((((CH[(int)(7)].SLOT[(int)(0)].phase >> 16) >> 7) & unchecked((uint)(1)))));
            byte bit3 = unchecked((byte)((((CH[(int)(7)].SLOT[(int)(0)].phase >> 16) >> 3) & unchecked((uint)(1)))));
            byte bit2 = unchecked((byte)((((CH[(int)(7)].SLOT[(int)(0)].phase >> 16) >> 2) & unchecked((uint)(1)))));
            byte res1 = unchecked((byte)(((unchecked((int)(bit2)) ^ unchecked((int)(bit7))) | unchecked((int)(bit3)))));
            uint phase = unchecked((uint)(((res1 != 0) ? (512 | (208 >> 2)) : 208)));
            byte bit5e = unchecked((byte)((((CH[(int)(8)].SLOT[(int)(1)].phase >> 16) >> 5) & unchecked((uint)(1)))));
            byte bit3e = unchecked((byte)((((CH[(int)(8)].SLOT[(int)(1)].phase >> 16) >> 3) & unchecked((uint)(1)))));
            byte res2 = unchecked((byte)((unchecked((int)(bit3e)) | unchecked((int)(bit5e)))));
            if ((res2 != 0)) phase = unchecked((uint)((512 | (208 >> 2))));
            if (((phase & unchecked((uint)(512))) != 0)) {
            if ((noise != 0)) phase = unchecked((uint)((512 | 208)));
            } else {
            if ((noise != 0)) phase = unchecked((uint)((208 >> 2)));
            }
            output[(int)(1)] += (op_calc((phase << 16), env, 0, CH[(int)(7)].SLOT[(int)(0)].wavetable)) * _channelVolumes[7] / 100;
            }
            env = ((unchecked((int)(CH[(int)(7)].SLOT[(int)(1)].state)) != 0) ? ((unchecked((uint)(CH[(int)(7)].SLOT[(int)(1)].TLL)) + unchecked((uint)(CH[(int)(7)].SLOT[(int)(1)].volume))) + (LFO_AM & CH[(int)(7)].SLOT[(int)(1)].AMmask)) : unchecked((uint)((((11 * 2) * 256) >> 5))));
            if ((env < unchecked((uint)((((11 * 2) * 256) >> 5))))) {
            byte bit8 = unchecked((byte)((((CH[(int)(7)].SLOT[(int)(0)].phase >> 16) >> 8) & unchecked((uint)(1)))));
            uint phase = unchecked((uint)(((bit8 != 0) ? 512 : 256)));
            if ((noise != 0)) phase ^= unchecked((uint)(256));
            output[(int)(1)] += (op_calc((phase << 16), env, 0, CH[(int)(7)].SLOT[(int)(1)].wavetable)) * _channelVolumes[7] / 100;
            }
            env = ((unchecked((int)(CH[(int)(8)].SLOT[(int)(0)].state)) != 0) ? ((unchecked((uint)(CH[(int)(8)].SLOT[(int)(0)].TLL)) + unchecked((uint)(CH[(int)(8)].SLOT[(int)(0)].volume))) + (LFO_AM & CH[(int)(8)].SLOT[(int)(0)].AMmask)) : unchecked((uint)((((11 * 2) * 256) >> 5))));
            if ((env < unchecked((uint)((((11 * 2) * 256) >> 5))))) output[(int)(1)] += (op_calc(CH[(int)(8)].SLOT[(int)(0)].phase, env, 0, CH[(int)(8)].SLOT[(int)(0)].wavetable)) * _channelVolumes[8] / 100;
            env = ((unchecked((int)(CH[(int)(8)].SLOT[(int)(1)].state)) != 0) ? ((unchecked((uint)(CH[(int)(8)].SLOT[(int)(1)].TLL)) + unchecked((uint)(CH[(int)(8)].SLOT[(int)(1)].volume))) + (LFO_AM & CH[(int)(8)].SLOT[(int)(1)].AMmask)) : unchecked((uint)((((11 * 2) * 256) >> 5))));
            if ((env < unchecked((uint)((((11 * 2) * 256) >> 5))))) {
            byte bit7 = unchecked((byte)((((CH[(int)(7)].SLOT[(int)(0)].phase >> 16) >> 7) & unchecked((uint)(1)))));
            byte bit3 = unchecked((byte)((((CH[(int)(7)].SLOT[(int)(0)].phase >> 16) >> 3) & unchecked((uint)(1)))));
            byte bit2 = unchecked((byte)((((CH[(int)(7)].SLOT[(int)(0)].phase >> 16) >> 2) & unchecked((uint)(1)))));
            byte res1 = unchecked((byte)(((unchecked((int)(bit2)) ^ unchecked((int)(bit7))) | unchecked((int)(bit3)))));
            uint phase = unchecked((uint)(((res1 != 0) ? 768 : 256)));
            byte bit5e = unchecked((byte)((((CH[(int)(8)].SLOT[(int)(1)].phase >> 16) >> 5) & unchecked((uint)(1)))));
            byte bit3e = unchecked((byte)((((CH[(int)(8)].SLOT[(int)(1)].phase >> 16) >> 3) & unchecked((uint)(1)))));
            byte res2 = unchecked((byte)((unchecked((int)(bit3e)) | unchecked((int)(bit5e)))));
            if ((res2 != 0)) phase = unchecked((uint)(768));
            output[(int)(1)] += (op_calc((phase << 16), env, 0, CH[(int)(8)].SLOT[(int)(1)].wavetable)) * _channelVolumes[8] / 100;
            }
        }
    }
}
}
