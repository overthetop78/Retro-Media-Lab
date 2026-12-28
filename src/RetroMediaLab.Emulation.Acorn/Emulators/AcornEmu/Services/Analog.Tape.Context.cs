using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;

internal sealed partial class AnalogTape
{
    internal AnalogTapeState CaptureState() => new()
    {
        Clock = clock,
        Mode = signalMode,
        Signal = CopyStateSignal(_signal),
        Settings = _settings,
        Recorded = _recorded?.ToArray(),
        Position = _position,
        SamplePhase = _samplePhase,
        EdgeTicks = _edgeTicks,
        InputLevel = _inputLevel,
        HasLevel = _hasLevel,
        PublishedInputSignal = _publishedInputSignal,
        OutputBit = _outputBit,
        OutputLevel = _outputLevel,
        OutputPhase = _outputPhase,
        Writable = _writable,
        SeekTarget = _seekTarget,
        Latency = _latency,
        Operation = _operation,
        State = _state,
        InputBit = InputBit,
        HasChanges = HasChanges,
    };

    internal bool CanRestoreState(AnalogTapeState s) => s is not null &&
        s.Clock == clock && s.Mode == signalMode && s.Settings is not null &&
        Enum.IsDefined(s.State) && (s.Operation is null || Enum.IsDefined(s.Operation.Value)) &&
        s.Position >= 0 && s.Position <= (s.Recorded?.Length ?? s.Signal?.Samples.Length ?? 0) &&
        s.SamplePhase >= 0 && s.SamplePhase < clock && s.OutputPhase >= 0 && s.OutputPhase < clock &&
        s.EdgeTicks >= 0 && s.Latency >= 0 && (s.Signal is null || s.Signal.SampleRate > 0);

    internal void RestoreState(AnalogTapeState s)
    {
        if (!CanRestoreState(s)) throw new ArgumentException(null, nameof(s));
        _signal = CopyStateSignal(s.Signal);
        _settings = s.Settings;
        _recorded = s.Recorded?.ToList();
        _position = s.Position;
        _samplePhase = s.SamplePhase;
        _edgeTicks = s.EdgeTicks;
        _inputLevel = s.InputLevel;
        _hasLevel = s.HasLevel;
        _publishedInputSignal = s.PublishedInputSignal;
        _outputBit = s.OutputBit;
        _outputLevel = s.OutputLevel;
        _outputPhase = s.OutputPhase;
        _writable = s.Writable;
        _seekTarget = s.SeekTarget;
        _latency = s.Latency;
        _operation = s.Operation;
        _state = s.State;
        InputBit = s.InputBit;
        HasChanges = s.HasChanges;
    }

    private static EmulationTapeSignal? CopyStateSignal(EmulationTapeSignal? s) => s is null ? null : new(
        s.Samples.ToArray(), s.SampleRate, s.BlockPositions?.ToArray(),
        s.Blocks?.Select(block => new EmulationTapeBlock(block.SamplePosition, block.Data.ToArray(),
            block.IntegrityValid, new Dictionary<string, string>(block.Metadata))).ToArray());
}
