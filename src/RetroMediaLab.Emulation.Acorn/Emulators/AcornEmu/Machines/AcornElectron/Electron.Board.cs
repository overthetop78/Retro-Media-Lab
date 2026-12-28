using RetroMediaLab.Chips.CPU.Common.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Enums;
using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using ElectronConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Constants.ElectronConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Services;

/// <summary>Carte Electron 32K : 6502, RAM partagée avec la vidéo et ULA de la machine.</summary>
internal sealed partial class ElectronMachine : ICpuBus, ICpuBusCyclePins, IAcornMachine
{
    public long? ProcessorClockHz => ElectronConstants.CpuClock;
    private readonly byte[] _ram = new byte[ElectronConstants.RamBytes];
    private readonly byte[] _basic;
    private readonly byte[] _mos;
    private readonly Cpu6502 _cpu;
    private readonly ElectronKeyboard _keyboard = new();
    private readonly AnalogTape _tape = new(ElectronConstants.CpuClock, TapeSignalMode.DirectWaveform);
    private readonly ElectronUla _ula;
    private readonly List<short> _audio = [];
    private int _audioPhase;
    private long _ticks;
    private bool _break;

    internal ElectronMachine(ReadOnlySpan<byte> mos, ReadOnlySpan<byte> basic)
    {
        if (mos.Length != ElectronConstants.RomBytes) throw new ArgumentException(nameof(mos));
        if (basic.Length != ElectronConstants.RomBytes) throw new ArgumentException(nameof(basic));
        _mos = mos.ToArray();
        _basic = basic.ToArray();
        _ula = new ElectronUla(this, _tape);
        _cpu = new Cpu6502(this);
        Reset(true);
    }

    public bool Irq => _ula.Irq;
    public bool Nmi => _ula.Nmi;
    public bool ResetRequested => _break;
    public Action<ReadOnlyMemory<byte>>? NetworkFrameTransmitted { get; set; }
    public Action<int>? NetworkPoll { get; set; }

    private long _runningField;
    private Func<bool>? _framePending;
    private bool FramePending() => _ula.VideoFrame == _runningField;

    public byte[] RunFrame()
    {
        var frame = _ula.VideoFrame;
        if (_cpu.UseDynarec)
        {
            _runningField = frame;
            _cpu.RunInstructionsWhile(_framePending ??= FramePending);
        }
        else
        {
            while (_ula.VideoFrame == frame) _cpu.Step();
        }
        return _ula.CompletedVideoFrame;
    }

    public short[] DrainAudio(bool discard = false)
    {
        var result = discard ? Array.Empty<short>() : _audio.ToArray();
        _audio.Clear();
        return result;
    }

    public void Tick()
    {
        if (_break && _cpuPrepared) EndCpuAccess();
        _ticks++;
        _ula.Tick();
        _audioPhase += ElectronConstants.AudioSampleRate;
        if (_audioPhase < ElectronConstants.CpuClock) return;
        _audioPhase -= ElectronConstants.CpuClock;
        _audio.Add((short)Math.Clamp(_ula.SoundSample + _tape.MonitorSample, short.MinValue, short.MaxValue));
    }

    public void SetInput(EmulationInputSnapshot snapshot)
    {
        _keyboard.SetInput(snapshot);
        _break = _keyboard.Break;
    }

    public void Reset(bool cold)
    {
        EndCpuAccess();
        if (cold)
        {
            Array.Clear(_ram);
            _ula.ResetVideo();
            _keyboard.Reset();
            _break = false;
            _audio.Clear();
            _audioPhase = 0;
            _ticks = 0;
            _tape.ResetHardware();
        }
        _ula.Reset(cold);
        _cpu.Reset();
    }

    public byte[]? ReadNonvolatileMemory() => null;
    public void WriteNonvolatileMemory(ReadOnlySpan<byte> bytes) { }
    public bool ReceiveNetworkFrame(ReadOnlySpan<byte> frame, bool validFcs = true) => false;
    public void SetNetworkLine(bool clockPresent, bool clearToSend = true, bool idle = true) { }
}
