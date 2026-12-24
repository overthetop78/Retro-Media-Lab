namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Accurate
    {

        internal ushort MonitorData => _monitorData;

        internal Accurate(Memory<byte> ram, Scsp.Dsp dsp)
        {
            _ram = ram;
            _dsp = dsp;
            Reset();
        }

        internal void Reset()
        {
            Array.Clear(_slotRegisters);
            for (int i = 0; i < SoundSlotCount; i++)
            {
                _slots[i] = new Slot { EnvLevel = EnvelopeMaximum, EnvPhase = EnvelopePhase.Release, LFOTimeCounter = LfoInitialCounter };
                RecalcShortWaveMask(_slots[i]);
            }
            Array.Clear(_soundStack);
            Array.Clear(_soundStackDelayer);
            _keyExecute = false;
            _lfsr = NoiseInitialState;
            _globalCounter = 0;
            _mvol = 0;
            _masterVolume = _monitorData = 0;
            Dac18Bit = false;
        }


        internal void SetMasterVolume(int value)
        {
            _mvol = value & SoundMasterVolumeMask;
            _masterVolume = MasterVolumeGainTable[_mvol];
        }


    }
}
