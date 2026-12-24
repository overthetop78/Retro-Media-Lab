namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private int GetPipelineModulationStackIndex(Slot slot, int mdsl)
    {
        unchecked
        {
            return (mdsl + slot.State.Num) & (SoundStackCount - 1);
        }
    }

    private void KeyOn(Slot slot)
    {
        unchecked
        {
            if (slot.State.Envelope == EnvelopeState.Release)
            {
                slot.State.Envelope = EnvelopeState.Attack;
                slot.State.Attenuation = PipelineInitialAttenuation;
                slot.State.SampleCounter = 0;
                slot.State.StepCount = 0;
                slot.State.SampleOffset = 0;
                slot.State.Backwards = 0;
                slot.State.WaveformPhaseValue = 0;
                slot.State.EnvelopeStepsTaken = 0;

            }
        }
    }

    private void KeyOnEx()
    {
        unchecked
        {
            int channel;
            for (channel = 0; channel < SoundSlotCount; channel++)
            {
                if (_slots[channel].Regs.Kb != 0)
                    KeyOn(_slots[channel]);
                else if (_slots[channel].State.Envelope != EnvelopeState.Release)
                    ChangeEnvelopeState(_slots[channel], EnvelopeState.Release);
            }
        }
    }

    private void ResetPipelineSlots()
    {
        unchecked
        {
            int slotNum;
            Array.Clear(_soundStack);
            Array.Clear(_panGains);

            for (slotNum = 0; slotNum < SoundSlotCount; slotNum++)
            {
                _slots[slotNum] = new Slot();
                _slots[slotNum].State.Attenuation = PipelineEnvelopeMaximum;
                _slots[slotNum].State.Envelope = EnvelopeState.Release;
                _slots[slotNum].State.Num = slotNum;
            }

            InitializePipelineLfoTables();
            _dsp.Reset();
            _sampleGeneratorCyclesRemaining = 0;
        }
    }

}
