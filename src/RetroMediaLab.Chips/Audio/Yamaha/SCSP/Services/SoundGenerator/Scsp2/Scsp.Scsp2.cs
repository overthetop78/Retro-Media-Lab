// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2007 Theo Berkau
// Copyright 2006 Guillaume Duhamel
// Copyright 2010 Andrew Church
// Translated from Yabause scsp2.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using System.Runtime.ExceptionServices;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private const int Scsp2TableLength = 1024;
    private const int Scsp2FractionBits = 10;
    private const int Scsp2DecayStart = 1024 << Scsp2FractionBits;
    private const int Scsp2DecayEnd = (2048 << Scsp2FractionBits) - 1;
    private const int Scsp2AttackTime = 8 * 44100;
    private const int Scsp2DecayTime = 12 * Scsp2AttackTime;

    private enum Scsp2EnvelopePhase { Release, Sustain, Decay, Attack }

    private delegate void Scsp2AudioGenerator(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right);

    private readonly Scsp2Slot[] _scsp2Slots = new Scsp2Slot[32];
    private readonly int[] _scsp2Envelope = new int[2 * Scsp2TableLength];
    private readonly int[,] _scsp2Amplitude = new int[4, Scsp2TableLength];
    private readonly int[,] _scsp2Frequency = new int[4, Scsp2TableLength];
    private readonly int[] _scsp2LfoStep = new int[32];
    private readonly int[] _scsp2AttackRate = new int[78];
    private readonly int[] _scsp2DecayRate = new int[78];
    private readonly int[] _scsp2TotalLevel = new int[256];

    private const int ScspSoundBufferSize = 10 * (44100 / 50);
    private readonly int[] _newOutputLeft = new int[ScspSoundBufferSize];
    private readonly int[] _newOutputRight = new int[ScspSoundBufferSize];
    private int _newOutputPosition;
    private int _newOutputRemaining;
    private bool _scspFrameAccurate;
    private const uint ScspClockFrequency = 44100 * 256;
    private const uint ScspClockMaxExecution = ScspClockFrequency / 1000;
    private const uint ScspClockIncrementNtsc = (uint)(((ulong)ScspClockFrequency << 20) * 1001 / 60000 / 263 / 10);
    private const uint ScspClockIncrementPal = (uint)(((ulong)ScspClockFrequency << 20) / 50 / 313 / 10);
    private uint _scspClockIncrement = ScspClockIncrementNtsc;
    private uint _scspClockFraction;
    private uint _scspSampleTimer;
    private const int Scsp2CddaSectorSize = 2352;
    private const int Scsp2CddaNumBuffers = 3;
    private const int Scsp2CddaDelaySamples = 100;
    private readonly byte[] _scsp2Cdda = new byte[Scsp2CddaNumBuffers * Scsp2CddaSectorSize];
    private volatile int _scsp2CddaNextIn;
    private volatile int _scsp2CddaNextOut;
    private int _scsp2CddaDelay;
    private bool _dmaActive;

    private Thread? _scsp2Thread;
    private AutoResetEvent? _scsp2WakeEvent;
    private bool _scsp2ThreadRunning;
    private ExceptionDispatchInfo? _scsp2ThreadFailure;
    private uint _scsp2Clock;
    private uint _scsp2ClockTarget;
    private uint _scsp2WriteAddress;
    private uint _scsp2WriteData;
    private int _scsp2WriteSize;
    private int _scsp2MainInterruptPending;

    public void SetFrameAccurate(bool enabled)
    {
        SynchronizeScsp2Thread();
        _scspFrameAccurate = enabled;
    }

    private void StartScsp2Thread()
    {
        var thread = new Thread(RunScsp2Thread) { IsBackground = true, Name = "Saturn SCSP2" };
        var wakeEvent = new AutoResetEvent(false);
        _scsp2WakeEvent = wakeEvent;
        Volatile.Write(ref _scsp2ThreadRunning, true);
        try
        {
            thread.Start();
            _scsp2Thread = thread;
        }
        catch (ThreadStateException) { }
        catch (OutOfMemoryException) { }
        finally
        {
            if (_scsp2Thread is null)
            {
                Volatile.Write(ref _scsp2ThreadRunning, false);
                _scsp2WakeEvent = null;
                wakeEvent.Dispose();
            }
        }
    }

    private void StopScsp2Thread()
    {
        Thread? thread = _scsp2Thread;
        if (thread is null)
            return;

        AutoResetEvent wakeEvent = _scsp2WakeEvent!;
        try
        {
            Volatile.Write(ref _scsp2ThreadRunning, false);
            wakeEvent.Set();
        }
        finally
        {
            try { thread.Join(); }
            finally
            {
                _scsp2Thread = null;
                _scsp2WakeEvent = null;
                wakeEvent.Dispose();
            }
        }
    }

    private void WaitForScsp2Progress()
    {
        Volatile.Read(ref _scsp2ThreadFailure)?.Throw();
        if (!Volatile.Read(ref _scsp2ThreadRunning))
        {
            Volatile.Read(ref _scsp2ThreadFailure)?.Throw();
            throw new ObjectDisposedException(nameof(Scsp));
        }
        _scsp2WakeEvent!.Set();
        Thread.Yield();
    }

    private void SynchronizeScsp2Thread()
    {
        if (_scsp2Thread is null)
            return;

        Volatile.Read(ref _scsp2ThreadFailure)?.Throw();
        while (Volatile.Read(ref _scsp2Clock) != _scsp2ClockTarget)
            WaitForScsp2Progress();
    }

    private bool QueueScsp2Write(uint address, uint data, int size)
    {
        if (_scsp2Thread is null)
            return false;

        Volatile.Read(ref _scsp2ThreadFailure)?.Throw();
        _scsp2WriteAddress = address & 0xFFF;
        _scsp2WriteData = data;
        Volatile.Write(ref _scsp2WriteSize, size);
        while (Volatile.Read(ref _scsp2WriteSize) != 0)
            WaitForScsp2Progress();
        return true;
    }

    // scsp2.c, ScspExec.
    public void ExecuteNewScsp(uint decilines)
    {
        _scspClockFraction = unchecked(_scspClockFraction + _scspClockIncrement * decilines);
        uint cycles = _scspClockFraction >> 20;
        _scspClockFraction &= 0xFFFFF;
        if (_scsp2Thread is null)
        {
            ExecuteScspCycles(cycles);
            return;
        }

        Volatile.Read(ref _scsp2ThreadFailure)?.Throw();
        uint newTarget = unchecked(_scsp2ClockTarget + cycles);
        Volatile.Write(ref _scsp2ClockTarget, newTarget);
        while (unchecked(newTarget - Volatile.Read(ref _scsp2Clock)) > ScspClockMaxExecution)
            WaitForScsp2Progress();
        if (Interlocked.Exchange(ref _scsp2MainInterruptPending, 0) != 0)
            _registers.SendMainInterrupt();
    }

    // scsp2.c, ScspThread.
    private void RunScsp2Thread()
    {
        AutoResetEvent wakeEvent = _scsp2WakeEvent!;
        try
        {
            while (Volatile.Read(ref _scsp2ThreadRunning))
            {
                int writeSize = Volatile.Read(ref _scsp2WriteSize);
                if (writeSize != 0)
                {
                    uint address = _scsp2WriteAddress;
                    uint data = _scsp2WriteData;
                    if (writeSize == 1)
                        WriteByteDirect(address, unchecked((byte)data));
                    else if (writeSize == 2)
                        WriteWordDirect(address, unchecked((ushort)data));
                    else
                    {
                        WriteWordDirect(address, (ushort)(data >> 16));
                        WriteWordDirect(address + 2, unchecked((ushort)data));
                    }

                    Volatile.Write(ref _scsp2WriteSize, 0);
                }

                uint clock = _scsp2Clock;
                uint cycles = Math.Min(unchecked(Volatile.Read(ref _scsp2ClockTarget) - clock), ScspClockMaxExecution);
                if (cycles > 0)
                {
                    ExecuteScspCycles(cycles);
                    Volatile.Write(ref _scsp2Clock, unchecked(clock + cycles));
                    Thread.Yield();
                }
                else
                    wakeEvent.WaitOne();
            }
        }
        catch (Exception failure)
        {
            Volatile.Write(ref _scsp2ThreadFailure, ExceptionDispatchInfo.Capture(failure));
        }
        finally
        {
            Volatile.Write(ref _scsp2ThreadRunning, false);
        }
    }

    // scsp2.c, ScspDoExec.
    private void ExecuteScspCycles(uint cycles)
    {
        uint sampleCount = 0;
        uint cyclesLeft = cycles;
        while (cyclesLeft > 0)
        {
            uint sliceCycles = cyclesLeft;
            if ((_soundInterruptEnable & 0x40) != 0)
                sliceCycles = Math.Min(sliceCycles, TimerCyclesLeft(_timers[0]));
            if ((_soundInterruptEnable & 0x80) != 0)
                sliceCycles = Math.Min(sliceCycles, TimerCyclesLeft(_timers[1]));
            if ((_soundInterruptEnable & 0x100) != 0)
                sliceCycles = Math.Min(sliceCycles, TimerCyclesLeft(_timers[2]));

            _scspSampleTimer += sliceCycles;
            uint samples = _scspSampleTimer >> 8;
            _scspSampleTimer &= 0xFF;
            cyclesLeft -= sliceCycles;
            sampleCount += samples;

            ExecuteSoundCpu((int)sliceCycles);
            UpdateTimers(samples);
        }

        int audioFree;
        if (_scspFrameAccurate)
        {
            int samplesLeft = (int)sampleCount;
            if (_newOutputRemaining + samplesLeft > ScspSoundBufferSize)
            {
                int overrun = _newOutputRemaining + samplesLeft - ScspSoundBufferSize;
                _newOutputRemaining -= overrun;
            }

            while (samplesLeft > 0)
            {
                if (_newOutputPosition >= ScspSoundBufferSize)
                    _newOutputPosition = 0;
                int count = Math.Min(samplesLeft, ScspSoundBufferSize - _newOutputPosition);
                GenerateScsp2Audio(_newOutputLeft.AsSpan(_newOutputPosition, count),
                    _newOutputRight.AsSpan(_newOutputPosition, count));
                _newOutputPosition += count;
                _newOutputRemaining += count;
                samplesLeft -= count;
            }

            while (_newOutputRemaining > 0 && (audioFree = _registers.GetAudioSpace()) > 0)
            {
                int outputStart = _newOutputPosition - _newOutputRemaining;
                if (outputStart < 0)
                    outputStart += ScspSoundBufferSize;
                audioFree = Math.Min(audioFree, _newOutputRemaining);
                audioFree = Math.Min(audioFree, ScspSoundBufferSize - outputStart);
                _registers.UpdateAudio(_newOutputLeft.AsSpan(outputStart, audioFree),
                    _newOutputRight.AsSpan(outputStart, audioFree), audioFree);
                _newOutputRemaining -= audioFree;
            }
        }
        else if ((audioFree = _registers.GetAudioSpace()) > 0)
        {
            audioFree = Math.Min(audioFree, ScspSoundBufferSize);
            GenerateScsp2Audio(_newOutputLeft.AsSpan(0, audioFree), _newOutputRight.AsSpan(0, audioFree));
            _registers.UpdateAudio(_newOutputLeft.AsSpan(0, audioFree),
                _newOutputRight.AsSpan(0, audioFree), audioFree);
        }
    }

}
