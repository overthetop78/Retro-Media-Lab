using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private readonly SlotPanGains[] _panGains = new SlotPanGains[32];

    private static void CalculatePanGains(int level, int pan, out int leftGain, out int rightGain)
    {
        if (level == 0)
        {
            leftGain = rightGain = 0;
            return;
        }

        int gain = 0x80 << level;
        int panGain = gain >> ((pan & 0xF) >> 1);
        if ((pan & 1) != 0)
            panGain -= panGain >> 2;
        if ((pan & 0xF) == 0xF)
            panGain = 0;

        leftGain = (pan & 0x10) != 0 ? gain : panGain;
        rightGain = (pan & 0x10) != 0 ? panGain : gain;
    }

    private static int ApplySendLevel(int sample, int level)
    {
        return level == 0 ? 0 : sample >> (7 - level);
    }

    public void GenerateSample(int rbp, int rbl, ref short outL, ref short outR, int mvol, short cdInL, short cdInR)
    {
        if (_accurate is not null)
        {
            _accurate.SetMasterVolume(mvol);
            _accurate.RunSample(rbp, rbl, cdInL, cdInR, _monitorSlot, out outL, out outR);
            return;
        }
        unchecked
        {
            int left = 0;
            int right = 0;

            for (int stepNum = 0; stepNum < 32; stepNum++)
            {
                int lastStep = (stepNum - 6) & 0x1f;

                Op1(_slots[stepNum]);
                Op2(_slots[(stepNum - 1) & 0x1f]);
                Op3(_slots[(stepNum - 2) & 0x1f]);
                Op4(_slots[(stepNum - 3) & 0x1f]);
                Op5(_slots[(stepNum - 4) & 0x1f]);
                Op6(_slots[(stepNum - 5) & 0x1f]);
                Op7(_slots[(stepNum - 6) & 0x1f]);

                short mixsInput = (short)ApplySendLevel(
                    _slots[lastStep].State.Output, _slots[lastStep].Regs.Imxl);

                ref readonly SlotPanGains gains = ref _panGains[lastStep];
                if ((gains.DirectGainLeft | gains.DirectGainRight) != 0)
                {
                    int sample = _slots[lastStep].State.Output;
                    left += (sample * gains.DirectGainLeft) >> 14;
                    right += (sample * gains.DirectGainRight) >> 14;
                }

                _dsp.SetMix((uint)_slots[lastStep].Regs.Isel, (uint)mixsInput);

            }

            _dsp.SetRblRbp((uint)rbl, (uint)rbp);
            _dsp.SetExternalInputs((uint)cdInL, (uint)cdInR);

            _dsp.Execute();

            for (int i = 0; i < 18; i++)
            {
                ref readonly SlotPanGains gains = ref _panGains[i];
                if ((gains.EffectGainLeft | gains.EffectGainRight) != 0)
                {
                    int sample = (short)_dsp.GetEffectOut(i);
                    left += (sample * gains.EffectGainLeft) >> 14;
                    right += (sample * gains.EffectGainRight) >> 14;
                }
            }

            int mvolShift = 0xF - mvol;
            outL = (short)Math.Clamp(left >> mvolShift, short.MinValue, short.MaxValue);
            outR = (short)Math.Clamp(right >> mvolShift, short.MinValue, short.MaxValue);
        }
    }

}
