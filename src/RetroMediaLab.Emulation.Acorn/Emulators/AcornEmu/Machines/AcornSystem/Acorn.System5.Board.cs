using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Floppy.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Video.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;
using MosExecution = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Mos6502ExecutionConstants;
using RetroMediaLab.Chips.CPU.Common.Interfaces;
using RetroMediaLab.Chips.CPU.Common.Contracts;
using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Hardware.SystemTape.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemClock.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemCpuClock.Services;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Services;
using RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using KeyboardPins = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Constants.SystemKeyboardConstants;
using VideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Video.Constants.AcornSystem5VideoConstants;
using SystemConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.Common.Constants.SystemConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5;
/// <summary>Bus Eurocard du montage AcornSystem5Board.</summary>
internal sealed partial class AcornSystem5Board : ICpuBus, IAcornMachine, IDisposable
{
    public long? ProcessorClockHz => _clock;
    public int? VideoWidth => _video is null ? null : VideoConstants.Width;
    public int? VideoHeight => _video is null ? null : VideoConstants.Height;
    public EmulationVideoScanMode VideoScanMode => _video?.ScanMode ?? EmulationVideoScanMode.Progressive;
    public double? VideoFramesPerSecond => _video?.CompletedFieldClocks > 0 ? (double)VideoClock / _video.CompletedFieldClocks : null;
    public VideoSegmentLevels? SegmentLevels => _display is null ? null : new(SystemConstants.DisplayDimRed, SystemConstants.DisplayRed);
    public double? VideoFrameDurationSeconds => (double)_lastFrameTicks / _clock;
    private int VideoClock => (SystemConstants.VideoCharacterClock);

    private readonly int _clock;
    private readonly byte[] _ram = new byte[SystemConstants.AddressBytes];
    private readonly bool[] _ramMapped = new bool[SystemConstants.AddressBytes];
    private readonly byte[] _rom;
    private readonly byte[] _basic;
    private readonly int _romStart;
    private readonly RamIo8154? _ramIo = null;
    private readonly Via6522? _via;
    private readonly SystemKeyboard _keyboard;
    private readonly AnalogTape _tape;
    private bool _tapeClockRequired;
    private readonly SystemTapeInterface? _tapeInterface = null;
    private long _nextTapeClock = long.MaxValue;
    private long _nextKeyboardClock = long.MaxValue;
    private byte _tapeInputPins = byte.MaxValue;
    private bool _tapeOutputHigh;
    private readonly AcornSystem5Video? _video;
    private readonly SystemHexDisplay? _display = null;
    private readonly Cpu6502 _cpu6502;
    private readonly Intel8271? _fdc;
    private readonly Intel8271Drive? _fdcDrive = null;
    private readonly SystemFloppyBoard? _floppyBoard;
    private readonly SystemFloppyDrive? _floppyConnector;
    private readonly IEmulationDiskImage? [] _disks = new IEmulationDiskImage? [SystemConstants.FloppyDrives];
    private readonly int[] _speeds = [SystemConstants.DefaultSpeedPercent, SystemConstants.DefaultSpeedPercent];
    private readonly List<short> _samples = [];
    private long _ticks;
    private long _nextFrame;
    private long _lastFrameTicks;
    private int _audioPhase;
    private bool _break;
    internal AcornSystem5Board(ReadOnlySpan<byte> rom, ReadOnlySpan<byte> characters, IReadOnlyList<(int Start, int Bytes)> ramCards, bool diskInterface, ReadOnlySpan<byte> basic = default, IReadOnlyList<int>? floppyHeads = null, bool groupStableSeparator = true)
    {
        _clock = SystemConstants.FastClock;
        var maximumRom = SystemConstants.MaximumRomBytes;
        if (rom.Length == 0 || rom.Length > maximumRom)
            throw new ArgumentException(nameof(rom));
        _rom = rom.ToArray();
        if (basic.Length != 0 && basic.Length != SystemConstants.BasicRomBytes)
            throw new ArgumentException(nameof(basic));
        _basic = basic.ToArray();
        _romStart = (SystemConstants.AddressBytes - rom.Length);
        Array.Fill(_ramMapped, true, 0, SystemConstants.CpuCardRamBytes);
        foreach (var (start, bytes) in ramCards)
        {
            if (start < 0 || bytes <= 0 || start > SystemConstants.AddressBytes - bytes)
                throw new ArgumentOutOfRangeException(nameof(ramCards));
            Array.Fill(_ramMapped, true, start, bytes);
        }

        _keyboard = new SystemKeyboard(_clock, asciiKeyboard: true);
        _keyboard.NextClockEventChanged = next => _nextKeyboardClock = next ?? long.MaxValue;
        _tape = new AnalogTape(_clock, _tapeInterface is null ? TapeSignalMode.FrequencyShiftKeying : TapeSignalMode.DirectWaveform);
        _tape.ActivityChanged += () => _tapeClockRequired = _tape.TapeActive;
        if (_tapeInterface is not null)
        {
            _tapeInterface.TapeOutputChanged = _tape.SetOutputLevel;
            _tapeInterface.InputPinsChanged = pins => _tapeInputPins = (byte)(pins | (byte.MaxValue ^ (KeyboardPins.TapeInputBit | KeyboardPins.TapeCarrierBit)));
            _tapeInterface.NextClockEventChanged = clock => _nextTapeClock = clock;
            // IC5.3 inverts the LM358 comparator before clocking IC4 / resetting IC6.
            _tape.InputSignalChanged = level => _tapeInterface.SetComparatorInput(!level, _ticks);
        }

        _via = new Via6522();
        _via?.SetPb6(true);
        {
            _video = new AcornSystem5Video(characters);
            if (_ramIo is { } ramIo)
            {
                ramIo.ReadPortB = () => _keyboard.DataWithStrobe;
                // PB7 is also the 8154's asynchronous STB/ACK input.
                _keyboard.StrobeChanged = ramIo.SetStrobe;
                ramIo.SetStrobe(!_keyboard.Strobe);
                ramIo.ReadPortA = () => _tapeInputPins;
                ramIo.PortAPinsChanged = value => SetTapeOutput((value & KeyboardPins.TapeOutputBit) != 0);
            }

            _via!.ReadPortA = () => _keyboard.DataWithStrobe;
        }

        if (diskInterface)
        {
            _fdc = new Intel8271(_clock);
            {
                _floppyBoard = new SystemFloppyBoard(_fdc, groupStableSeparator);
                _floppyConnector = new SystemFloppyDrive(_floppyBoard, floppyHeads);
            }
        }

        {
            _fastCpuBus = new SystemFastCpuBus(this);
            _cpu6502 = new Cpu6502(_fastCpuBus ?? (ICpuBus)this, _clock);
            // The CPU samples these retained input levels at its own phases.
            // Only mounted devices can publish a change; no board-wide polling is needed.
            _cpu6502.SetIrq(_via?.Irq == true);
            _cpu6502.SetNmi(_fdc?.Nmi == true);
            if (_via is not null)
                _via.IrqChanged = _cpu6502.SetIrq;
            if (_floppyBoard is not null)
                _floppyBoard.NmiChanged = high => _cpu6502.SetNmi(high == true);
            else if (_fdc is not null)
                _fdc.NmiChanged = _cpu6502.SetNmi;
        }

        if (_fastCpuBus is not null)
        {
            _fastClock = new SystemClockGenerator();
            _fastCpuClock = new SystemCpuClockControl(_clock);
            _fastAdvanceBatch = _fastClock.OscillatorFrequency / _clock;
            WireFastClock();
        }

        Reset(true);
    }

    public CpuBusControlSignals ControlSignals => CpuBusControlSignals.None;
    public bool Irq => _via?.Irq == true;
    public bool Nmi => _fdc?.Nmi == true;
    public Action<ReadOnlyMemory<byte>>? NetworkFrameTransmitted { get; set; }
    public Action<int>? NetworkPoll { get; set; }

    public void Reset(bool cold)
    {
        if (cold)
        {
            Array.Clear(_ram);
            if (_display is null)
                _keyboard.AdvanceTo(_ticks);
            _keyboard.Reset();
            _video?.Reset();
            _samples.Clear();
            _tapeOutputHigh = false;
            if (_tapeInterface is not null)
            {
                _tapeInterface.Reset(_ticks);
                _tapeInputPins = (byte)(_tapeInterface.InputPins | (byte.MaxValue ^ (KeyboardPins.TapeInputBit | KeyboardPins.TapeCarrierBit)));
                _nextTapeClock = _tapeInterface.NextClockEvent;
            }
        }

        _via?.Reset();
        _display?.Reset(_ticks);
        _ramIo?.Reset();
        if (cold || _tapeInterface is null)
            _tape.ResetHardware();
        if (_tapeInterface is not null)
            _tape.SetOutputLevel(_tapeInterface.TapeOutput);
        if (_floppyBoard is not null)
            _floppyBoard.SetResetLine(false);
        else
            _fdc?.Reset();
        _fdcDrive?.Reset();
        ResetFastCpu();
        _nextFrame = _ticks + _clock / SystemConstants.PresentationRate;
    }

    public byte[] RunFrame()
    {
        var start = _ticks;
        var field = _video?.Frame;
        // The display oscillator determines field completion. The keypad and an
        // unprogrammed CRTC retain their software presentation interval.
        while (_video?.IsProgrammed == true ? _video.Frame == field : _ticks < _nextFrame)
        {
            if (!TryRunPrivateClockPrefix())
                _fastClock!.AdvanceClocks(_fastAdvanceBatch);
        }

        _lastFrameTicks = _ticks - start;
        _nextFrame = _video is null ? _nextFrame + _clock / SystemConstants.PresentationRate : _ticks + _clock / SystemConstants.PresentationRate;
        return _video?.CompletedFrame ?? _display!.Render(_ticks);
    }

    public short[] DrainAudio(bool discard = false)
    {
        var samples = discard ? Array.Empty<short>() : _samples.ToArray();
        _samples.Clear();
        return samples;
    }

    public void Tick()
    {
        _fastClock!.AdvanceClocks(_fastAdvanceBatch);
    }

    private void TickReferenceClock(bool advanceVia, bool advanceVideo = true)
    {
        _ticks++;
        // The System 1 has a passive scanned keypad, not the ASCII keyboard's repeater.
        if (_ticks >= _nextKeyboardClock)
            _keyboard.AdvanceTo(_ticks);
        if (_ticks >= _nextTapeClock)
            _tapeInterface!.AdvanceTo(_ticks);
        if (_tapeClockRequired)
            _tape.Tick();
        _fdcDrive?.Tick();
        if (advanceVia)
            _via?.Tick();
        // VDU40 CLK is PH2 (1 MHz); VDU80 receives the fast card's 2 MHz.
        // The fast card uses its free-running 2 MHz output, even during CPU WAIT.
        if (advanceVideo)
            _video?.TickCharacter();
        _audioPhase += SystemConstants.AudioSampleRate;
        if (_audioPhase >= _clock)
        {
            _audioPhase -= _clock;
            _samples.Add((short)(_tape.MonitorSample / SystemConstants.TapeMonitorDivisor));
        }
    }

    private void SetTapeOutput(bool high)
    {
        if (_tapeOutputHigh == high)
            return;
        _tapeOutputHigh = high;
        if (_tapeInterface is null)
            _tape.SetOutputBit(high);
        else
            _tapeInterface.SetOutputBit(high, _ticks);
    }

    public void SetInput(EmulationInputSnapshot snapshot)
    {
        if (_display is null)
            _keyboard.AdvanceTo(_ticks);
        _keyboard.SetInput(snapshot);
        _via!.SetCa1(!_keyboard.Blank);
        if (_keyboard.Break && !_break)
            Reset(false);
        _break = _keyboard.Break;
    }

    public byte[]? ReadNonvolatileMemory() => null;
    public void WriteNonvolatileMemory(ReadOnlySpan<byte> bytes)
    {
    }

    public bool ReceiveNetworkFrame(ReadOnlySpan<byte> frame, bool validFcs = true) => false;
    public void SetNetworkLine(bool clockPresent, bool clearToSend = true, bool idle = true)
    {
    }

    public void SetOption(string key, string value)
    {
        if (key == MosExecution.Option)
        {
            _cpu6502.UseDynarec = Mos6502ExecutionFunctions.ReadValue(value);
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(key));
    }

    public void Dispose()
    {
        try
        {
            if (_fastCpuBus is not null && _via is not null)
                _via.ControlOutputsChanged = null;
            if (_fastCpuClock is not null)
            {
                _fastCpuClock.CpuClockChanged = null;
                _fastCpuClock.ReadyChanged = null;
            }

            _cpu6502.PhaseOutputsChanged = null;
        }
        finally
        {
            try
            {
                _cpu6502.Dispose();
            }
            finally
            {
                try
                {
                    _floppyConnector?.Dispose();
                }
                finally
                {
                    _floppyBoard?.Dispose();
                }
            }
        }
    }
}
