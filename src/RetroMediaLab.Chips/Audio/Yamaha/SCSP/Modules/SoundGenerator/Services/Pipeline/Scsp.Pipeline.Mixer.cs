namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{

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

            for (int stepNum = 0; stepNum < SoundSlotCount; stepNum++)
            {
                int lastStep = (stepNum - 6) & SoundSlotMask;

                AdvancePipelinePitch(_slots[stepNum]);
                AdvancePipelineSampleAddress(_slots[(stepNum - 1) & SoundSlotMask]);
                ReadPipelineSample(_slots[(stepNum - 2) & SoundSlotMask]);
                AdvancePipelineEnvelope(_slots[(stepNum - 3) & SoundSlotMask]);
                ApplyPipelineVolume(_slots[(stepNum - 4) & SoundSlotMask]);
                CommitPipelineSlot(_slots[(stepNum - 6) & SoundSlotMask]);

                short mixsInput = (short)ApplySendLevel(
                    _slots[lastStep].State.Output, _slots[lastStep].Regs.Imxl);

                ref readonly SlotPanGains gains = ref _panGains[lastStep];
                if ((gains.DirectGainLeft | gains.DirectGainRight) != 0)
                {
                    int sample = _slots[lastStep].State.Output;
                    left += (sample * gains.DirectGainLeft) >> PipelinePanGainBits;
                    right += (sample * gains.DirectGainRight) >> PipelinePanGainBits;
                }

                _dsp.SetMix((uint)_slots[lastStep].Regs.Isel, (uint)mixsInput);

            }

            _dsp.SetRblRbp((uint)rbl, (uint)rbp);
            _dsp.SetExternalInputs((uint)cdInL, (uint)cdInR);

            _dsp.Execute();

            for (int i = 0; i < PipelineOutputCount; i++)
            {
                ref readonly SlotPanGains gains = ref _panGains[i];
                if ((gains.EffectGainLeft | gains.EffectGainRight) != 0)
                {
                    int sample = (short)_dsp.GetEffectOut(i);
                    left += (sample * gains.EffectGainLeft) >> PipelinePanGainBits;
                    right += (sample * gains.EffectGainRight) >> PipelinePanGainBits;
                }
            }

            int masterGain = MasterVolumeGainTable[mvol & SoundMasterVolumeMask];
            outL = (short)Math.Clamp((left * masterGain) >> SoundMasterVolumeGainBits, short.MinValue, short.MaxValue);
            outR = (short)Math.Clamp((right * masterGain) >> SoundMasterVolumeGainBits, short.MinValue, short.MaxValue);
        }
    }

}
