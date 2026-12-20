using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.SCSP;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;

internal sealed partial class SaturnScspHost : IDisposable
{
    internal sealed record Connections(Func<int> NextRandom, Func<int> GetAudioSpace,
        Scsp.AudioOutput UpdateAudio, Action<int> ChangeAudioVideoFormat);
    private const int SoundBufferCount = 10;
    private readonly Connections _registers;
    private readonly Action _sendMainInterrupt;
    private readonly bool _useNewScsp;
    private readonly bool _useScsp2;
    public Scsp Chip { get; }

    public SaturnScspHost(Connections connections, Scsp.RegisterConnections hardware,
        bool useNewScsp, bool useScsp2 = false, bool useThreads = false)
        : this(connections, hardware, useScsp2 ? ScspEngine.Scsp2 : useNewScsp ? ScspEngine.Pipeline : ScspEngine.Legacy, useThreads) { }

    public SaturnScspHost(Connections connections, Scsp.RegisterConnections hardware,
        ScspEngine engine, bool useThreads = false)
    {
        _registers = connections;
        _sendMainInterrupt = hardware.SendMainInterrupt;
        _useNewScsp = engine != ScspEngine.Legacy;
        _useScsp2 = engine == ScspEngine.Scsp2;
        bool initialized = false;
        Scsp? chip = null;
        try
        {
            _soundCpu = new RetroMediaLab.Chips.CPU.Motorola.M68000.Mc68000(new(
                SoundCpuReadByte, SoundCpuReadWord, SoundCpuWriteByte, SoundCpuWriteWord));
            Chip = chip = new Scsp(hardware with
            {
                SendMainInterrupt = RequestMainInterrupt,
                SoundInterruptChanged = _soundCpu.SetInterruptLevel,
                SoundMemoryMappingChanged = UpdateSoundCpuFetch,
                SoundMemoryWritten = _soundCpu.NotifyWrite
            }, engine);
            if (!MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)Chip.SoundMemory.Ram,
                    out ArraySegment<byte> soundRam) || soundRam.Array is null || soundRam.Offset != 0)
                throw new InvalidOperationException(SaturnAudioConstants.SoundRamMappingInvalid);
            _soundRam = soundRam.Array;
            UpdateSoundCpuFetch();
            if (_useScsp2 && useThreads) StartScsp2Thread();
            initialized = true;
        }
        finally
        {
            if (!initialized)
            {
                try { StopScsp2Thread(); }
                finally
                {
                    try { chip?.Dispose(); }
                    finally { _soundCpu?.Dispose(); }
                }
            }
        }
    }

    public void Dispose()
    {
        try { StopScsp2Thread(); }
        finally
        {
            try { Chip.Dispose(); }
            finally { _soundCpu.Dispose(); }
        }
    }

    public void Reset()
    {
        SynchronizeScsp2Thread();
        Chip.Reset();
        if (_useScsp2)
        {
            _soundCpuRunning = false;
            _scspClockFraction = 0;
            Interlocked.Exchange(ref _scsp2MainInterruptPending, 0);
        }
        else if (_useNewScsp)
            _legacyNewOutputPosition = 0;
    }

    public void StartSoundCpu() { SynchronizeScsp2Thread(); StartSoundProcessor(); }
    public void StopSoundCpu() { SynchronizeScsp2Thread(); StopSoundProcessor(); }
    public void SynchronizeSoundCpu()
    {
        if (_useScsp2) SynchronizeScsp2Thread();
        else SynchronizeSoundProcessor();
    }
    public void SetFrameAccurate(bool enabled) => SynchronizeScsp2Thread();
    private void RequestMainInterrupt()
    {
        if (_scsp2Thread is null) _sendMainInterrupt();
        else Interlocked.Exchange(ref _scsp2MainInterruptPending, 1);
    }
    public void WriteByte(uint address, byte data)
    {
        if (!QueueScsp2Write(address, data, 1)) Chip.WriteByte(address, data);
    }
    public void WriteWord(uint address, ushort data)
    {
        if (!QueueScsp2Write(address, data, 2)) Chip.WriteWord(address, data);
    }
    public void WriteLong(uint address, uint data)
    {
        if (!QueueScsp2Write(address, data, 4)) Chip.WriteLong(address, data);
    }
    public void ExecuteNewScspMixer(int cycles)
    {
        if (Chip.ExecuteNewScspMixer(cycles, out int left, out int right))
        {
            if (_legacyNewOutputPosition < 900)
            {
                _legacyNewOutputLeft[_legacyNewOutputPosition] = left;
                _legacyNewOutputRight[_legacyNewOutputPosition] = right;
            }
            _legacyNewOutputPosition++;
        }
    }
    private readonly int[] _legacyNewOutputLeft = new int[900];
    private readonly int[] _legacyNewOutputRight = new int[900];
    private int _legacyNewOutputPosition;
    private int _soundLength = 44100 / 60;
    private int _soundLines = 263;
    private int[] _soundLeft = new int[(44100 / 60) * SoundBufferCount];
    private int[] _soundRight = new int[(44100 / 60) * SoundBufferCount];
    private int _soundGeneratePosition;
    private int _soundOutputLeft;
    private int _soundTimingLines;
    private int _soundTimingFraction;

    private const int ScspSoundBufferSize = 10 * (44100 / 50);
    private readonly int[] _newOutputLeft = new int[ScspSoundBufferSize];
    private readonly int[] _newOutputRight = new int[ScspSoundBufferSize];
    private int _newOutputPosition;
    private int _newOutputRemaining;
    private const uint ScspClockFrequency = 44100 * 256;
    private const uint ScspClockMaxExecution = ScspClockFrequency / 1000;
    private const uint ScspClockIncrementNtsc = (uint)(((ulong)ScspClockFrequency << 20) * 1001 / 60000 / 263 / 10);
    private const uint ScspClockIncrementPal = (uint)(((ulong)ScspClockFrequency << 20) / 50 / 313 / 10);
    private uint _scspClockIncrement = ScspClockIncrementNtsc;
    private uint _scspClockFraction;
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
            _sendMainInterrupt();
    }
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
                        Chip.WriteByte(address, unchecked((byte)data));
                    else if (writeSize == 2)
                        Chip.WriteWord(address, unchecked((ushort)data));
                    else
                    {
                        Chip.WriteWord(address, (ushort)(data >> 16));
                        Chip.WriteWord(address + 2, unchecked((ushort)data));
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
    public void ChangeVideoFormat(bool pal)
    {
        _scspClockIncrement = pal ? ScspClockIncrementPal : ScspClockIncrementNtsc;
        int frameRate = pal ? 50 : 60;
        _soundLength = 44100 / frameRate;
        _soundLines = pal ? 313 : 263;
        int bufferSize = _soundLength * SoundBufferCount;
        _soundLeft = new int[bufferSize];
        _soundRight = new int[bufferSize];
        _registers.ChangeAudioVideoFormat(frameRate);
    }
    public void Execute()
    {
        _soundTimingFraction += ((_soundLength << 16) + _soundLines / 2) / _soundLines;
        if (!_useNewScsp)
            Chip.UpdateTimers((uint)(_soundTimingFraction >> 16));
        _soundTimingFraction &= 0xFFFF;
        _soundTimingLines++;

        int bufferSize = _soundLeft.Length;
        if (_soundTimingLines >= _soundLines)
        {
            _soundTimingLines -= _soundLines;
            _soundTimingFraction = 0;

            if (_soundGeneratePosition + _soundLength > bufferSize)
                _soundGeneratePosition = 0;

            if (_soundOutputLeft + _soundLength > bufferSize)
            {
                int overrun = _soundOutputLeft + _soundLength - bufferSize;
                _soundOutputLeft -= overrun;
            }

            Span<int> left = _soundLeft.AsSpan(_soundGeneratePosition, _soundLength);
            Span<int> right = _soundRight.AsSpan(_soundGeneratePosition, _soundLength);
            left.Clear();
            right.Clear();
            if (_useNewScsp)
            {
                int count = Math.Min(_legacyNewOutputPosition, _soundLength);
                _legacyNewOutputLeft.AsSpan(0, count).CopyTo(left);
                _legacyNewOutputRight.AsSpan(0, count).CopyTo(right);
                _legacyNewOutputPosition = 0;
            }
            else
            {
                Chip.UpdateLegacySamples(left, right, _soundLength);
            }
            _soundGeneratePosition += _soundLength;
            _soundOutputLeft += _soundLength;
        }

        int audioSize;
        while (_soundOutputLeft > 0 && (audioSize = _registers.GetAudioSpace()) > 0)
        {
            int outputStart = _soundGeneratePosition - _soundOutputLeft;
            if (outputStart < 0)
                outputStart += bufferSize;
            if (audioSize > _soundOutputLeft)
                audioSize = _soundOutputLeft;
            if (audioSize > bufferSize - outputStart)
                audioSize = bufferSize - outputStart;

            _registers.UpdateAudio(_soundLeft.AsSpan(outputStart, audioSize),
                _soundRight.AsSpan(outputStart, audioSize), audioSize);
            _soundOutputLeft -= audioSize;
        }

        Chip.Execute();
    }
    private void ExecuteScspCycles(uint cycles)
    {
        uint sampleCount = ExecuteSoundCycles(cycles);
        int audioFree;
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
                Chip.GenerateScsp2Audio(_newOutputLeft.AsSpan(_newOutputPosition, count),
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

    }
}
