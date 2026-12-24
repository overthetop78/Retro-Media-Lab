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

        _dsp = new Scsp.Dsp(_soundRam);
        bool initialized = false;
        try
        {
            if (engine == ScspEngine.Accurate)
                _accurate = new Scsp.Accurate(_soundRam, _dsp);
            if (_useScsp2)
                InitializeScsp2Tables();
            else if (_accurate is null)
                InitializeLegacyTables();
            ResetState(notifyMemoryMapping: false);
            initialized = true;
        }
        finally
        {
            if (!initialized)
                _dsp.Dispose();
        }
    }

    public void ReleaseExecutionResources() => _dsp.ReleaseExecutionResources();

    public void Dispose()
    {
        _dsp.Dispose();
    }

    public void Reset() => ResetState(notifyMemoryMapping: true);

    private void ResetState(bool notifyMemoryMapping)
    {
        Array.Clear(_registerRam);
        bool memoryMappingChanged = _mem4b != 0;
        _mem4b = 0;
        if (notifyMemoryMapping && memoryMappingChanged)
            NotifySoundMemoryMappingChanged();
        _masterVolume = 0;
        _ringLength = 0;
        _ringBase = 0;
        _monitorSlot = 0;
        _callAddress = 0;
        _envelopePhase = 0;
        _envelopeLevel = 0;
        _dmaActive = false;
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
            _timers[index] = new Timer { Counter = 0, Reload = TimerReloadUnset };
        _timerSampleCounter = 0;
        _mainInterruptEnable = 0;
        _mainInterruptPending = 0;
        _soundInterruptEnable = 0;
        _soundInterruptPending = 0;
        _soundInterruptLevel0 = 0;
        _soundInterruptLevel1 = 0;
        _soundInterruptLevel2 = 0;
        SetSoundInterrupt(0);

        if (_accurate is null)
            ResetLegacySlots();

        if (_accurate is not null)
        {
            _dsp.Reset();
            _accurate.Reset();
            _sampleGeneratorCyclesRemaining = 0;
        }
        else if (_useScsp2)
        {
            Array.Clear(_soundStack);
            _dsp.Reset();
            ResetScsp2Slots();
            _scspSampleTimer = 0;
        }
        else if (_useNewScsp)
            ResetPipelineSlots();
        else
        {
            Array.Clear(_soundStack);
            _dsp.Reset();
        }

    }

}
