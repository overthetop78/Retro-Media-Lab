// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    public Scsp(RegisterConnections registers, bool useNewScsp, bool useScsp2 = false, bool useThreads = false)
    {
        _registers = registers;
        _useNewScsp = useNewScsp || useScsp2;
        _useScsp2 = useScsp2;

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

            _dsp = new ScspDsp(_soundRam);
            if (_useScsp2)
                InitializeScsp2Tables();
            else
                InitializeLegacyTables();
            Reset();
            if (_useScsp2 && useThreads)
                StartScsp2Thread();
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
        try
        {
            StopScsp2Thread();
        }
        finally
        {
            _soundCpuRunning = false;
            _soundCpu.Deinitialize();
        }
    }

    public void Reset()
    {
        if (_useScsp2)
            SynchronizeScsp2Thread();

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
            _timers[index] = new Timer { Counter = 0xFF00 };
        _mainInterruptEnable = 0;
        _mainInterruptPending = 0;
        _soundInterruptEnable = 0;
        _soundInterruptPending = 0;
        _soundInterruptLevel0 = 0;
        _soundInterruptLevel1 = 0;
        _soundInterruptLevel2 = 0;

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

        if (_useScsp2)
        {
            ResetScsp2Slots();
            _scspClockFraction = 0;
            _scspSampleTimer = 0;
            Interlocked.Exchange(ref _scsp2MainInterruptPending, 0);
            ClearCdda();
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
