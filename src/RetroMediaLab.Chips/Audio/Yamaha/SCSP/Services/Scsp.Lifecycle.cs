namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    public Scsp(RegisterConnections registers, bool useNewScsp, bool useScsp2 = false)
        : this(registers, useScsp2 ? ScspEngine.Scsp2 : useNewScsp ? ScspEngine.Pipeline : ScspEngine.Legacy) { }

    public Scsp(RegisterConnections registers, ScspEngine engine)
    {
        if (!Enum.IsDefined(engine)) throw new ArgumentOutOfRangeException(nameof(engine));
        Engine = engine;
        _registers = registers;
        _useNewScsp = engine != ScspEngine.Legacy;
        _useScsp2 = engine == ScspEngine.Scsp2;

        bool initialized = false;
        try
        {
            if (_soundCpu.Initialize() != 0)
                throw new InvalidOperationException("Failed to initialize the SCSP sound CPU.");

            _soundCpu.SetReadByte(SoundCpuReadByte);
            _soundCpu.SetReadWord(SoundCpuReadWord);
            _soundCpu.SetWriteByte(SoundCpuWriteByte);
            _soundCpu.SetWriteWord(SoundCpuWriteWord);
            UpdateSoundCpuFetch();

            _dsp = new Scsp.Dsp(_soundRam);
            if (engine == ScspEngine.Accurate)
                _accurate = new Scsp.Accurate(_soundRam, _dsp);
            if (_useScsp2)
                InitializeScsp2Tables();
            else if (_accurate is null)
                InitializeLegacyTables();
            Reset();
            initialized = true;
        }
        finally
        {
            if (!initialized)
                _soundCpu.Deinitialize();
        }
    }

    public void Dispose()
    {
        try { _soundCpuRunning = false; }
        finally
        {
            try { _dsp.Dispose(); }
            finally { _soundCpu.Deinitialize(); }
        }
    }

    public void Reset()
    {
        Array.Clear(_registerRam);
        _mem4b = 0;
        _masterVolume = 0;
        _ringLength = 0;
        _ringBase = 0;
        _monitorSlot = 0;
        _callAddress = 0;
        _dmaMemoryAddress = 0;
        _dmaRegisterAddress = 0;
        _dmaFlags = 0;
        _dmaLength = 0;
        _midiInputCount = 0;
        Array.Clear(_midiInput);
        _midiOutputCount = 0;
        Array.Clear(_midiOutput);
        _midiFlags = MidiInputEmpty | MidiOutputEmpty;
        for (int index = 0; index < _timers.Length; index++)
            _timers[index] = new Timer { Counter = 0, Reload = -1 };
        _timerSampleCounter = 0;
        _mainInterruptEnable = 0;
        _mainInterruptPending = 0;
        _soundInterruptEnable = 0;
        _soundInterruptPending = 0;
        _soundInterruptLevel0 = 0;
        _soundInterruptLevel1 = 0;
        _soundInterruptLevel2 = 0;
        _soundCpu.SetInterruptLevel(0);

        if (_accurate is null)
        {
            for (int i = 0; i < 32; i++)
            {
                _legacySlots[i] = new LegacySlot
                {
                    EnvelopeCounter = LegacyEnvelopeDecayEnd,
                    EnvelopePhase = LegacyEnvelopePhase.Release,
                    DirectLevelRight = 31,
                    DirectLevelLeft = 31,
                    EffectLevelRight = 31,
                    EffectLevelLeft = 31,
                    LfoFrequencyWave = _legacyLfoSawFrequency,
                    LfoEnvelopeWave = _legacyLfoSawEnvelope,
                };
            }
        }

        if (_accurate is not null)
        {
            _dsp.Reset();
            _accurate.Reset();
            _legacyNewCycles = 0;
        }
        else if (_useScsp2)
        {
            ResetScsp2Slots();
            _scspSampleTimer = 0;
            _soundCpuRunning = false;
        }
        else if (_useNewScsp)
            ResetNewScsp();
        else
        {
            Array.Clear(_soundStack);
            _dsp.Reset();
        }

    }

}
