using M68000Metadata = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000InstructionMetadata;
using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed record Cpu68000NativeFallback(ushort Opcode, string Handler, long Attempts);
public sealed record Cpu68000NativeProfile(long BoundaryExits, long MemoryDeniedExits, long CodeChangedExits,
    long NoCodeWindowFallbacks, long MissingBodyFallbacks, Cpu68000NativeFallback[] Fallbacks,
    long TotalTicks = 0, long NativeSelectionTicks = 0, long CompilationTicks = 0,
    long NativeExecutionTicks = 0, long FallbackTicks = 0);

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private readonly record struct NativeDiagnostics(
        long Entries, long Installations, long Retirements, int Cached,
        long TotalTicks, long CompilationTicks, long ExecutionTicks, long UniqueBuildAddresses);

    private bool _portableProfiling;
    private bool _useNativeGuestRegisters = true;
    private bool _useNativeStableCode;
    private Dictionary<ushort, long>? _portableFallbacks;
    private NativeDiagnostics _portableRetiredDiagnostics;
    private long _portableRetiredCold;
    private long _portableRetiredColdTicks;
    private long _portableRetiredDelayedCold;
    private long _portableRetiredDelayedEntries;
    private long _portableRetiredDelayedInstallations;
    private long _portableBoundaryExits;

    public long NativeBusAccessCount { get; private set; }
    public long NativeControlCallCount { get; private set; }

    public bool UseNativeGuestRegisters
    {
        get { lock (_portableGate) return _useNativeGuestRegisters; }
        set
        {
            lock (_portableGate)
            {
                EnsurePortableAlive();
                if (_useNativeGuestRegisters == value) return;
                if (_portableRunDepth != 0 || _portableExecutionDepth != 0)
                    throw new InvalidOperationException(M68000NativeConstants.StateError);
                _portableFrontend?.Dispose();
                _portableFrontend = null;
                _useNativeGuestRegisters = value;
            }
        }
    }

    public bool UseNativeStableCode
    {
        get { lock (_portableGate) return _useNativeStableCode; }
        set
        {
            lock (_portableGate)
            {
                EnsurePortableAlive();
                if (_portableRunDepth != 0 || _portableExecutionDepth != 0)
                    throw new InvalidOperationException(M68000NativeConstants.StateError);
                _useNativeStableCode = value;
            }
        }
    }

    private static NativeDiagnostics AddPortableDiagnostics(
        NativeDiagnostics before, NativeDiagnostics after)
        => new(before.Entries + after.Entries, before.Installations + after.Installations,
            before.Retirements + after.Retirements, after.Cached,
            before.TotalTicks + after.TotalTicks, before.CompilationTicks + after.CompilationTicks,
            before.ExecutionTicks + after.ExecutionTicks, before.UniqueBuildAddresses + after.UniqueBuildAddresses);

    private NativeDiagnostics CurrentPortableDiagnostics()
        => _portableFrontend is { } frontend
            ? AddPortableDiagnostics(_portableRetiredDiagnostics, frontend.Diagnostics)
            : _portableRetiredDiagnostics;

    private void CapturePortableDiagnostics(PortableFrontend frontend)
    {
        _portableRetiredDiagnostics = AddPortableDiagnostics(_portableRetiredDiagnostics,
            frontend.Diagnostics) with { Cached = 0 };
        _portableRetiredCold += frontend.ColdExecutions;
        _portableRetiredColdTicks += frontend.ColdTicks;
        _portableRetiredDelayedCold += frontend.DelayedColdExecutions;
        _portableRetiredDelayedEntries += frontend.DelayedEntries;
        _portableRetiredDelayedInstallations += frontend.DelayedInstallations;
    }

    public long NativeBlockBuildCount
    {
        get { lock (_portableGate) return CurrentPortableDiagnostics().Installations; }
    }
    public long DynamicBlockBuildCount => NativeBlockBuildCount;
    public long NativeBlockEntryCount
    {
        get { lock (_portableGate) return CurrentPortableDiagnostics().Entries; }
    }
    public long NativeCompilationTicks
    {
        get { lock (_portableGate) return CurrentPortableDiagnostics().CompilationTicks; }
    }
    public int NativeCachedBlockCount
    {
        get { lock (_portableGate) return CurrentPortableDiagnostics().Cached; }
    }
    public long NativeFallbackInstructionCount
    {
        get
        {
            lock (_portableGate) return _portableRetiredCold +
                (_portableFrontend?.ColdExecutions ?? 0) + _portableNestedCold;
        }
    }
    public long NativeDelayedBlockBuildCount
    {
        get { lock (_portableGate) return _portableRetiredDelayedInstallations + (_portableFrontend?.DelayedInstallations ?? 0); }
    }
    public long NativeDelayedBlockEntryCount
    {
        get { lock (_portableGate) return _portableRetiredDelayedEntries + (_portableFrontend?.DelayedEntries ?? 0); }
    }
    public long NativeDelayedFallbackInstructionCount
    {
        get { lock (_portableGate) return _portableRetiredDelayedCold + (_portableFrontend?.DelayedColdExecutions ?? 0) + _portableNestedDelayedCold; }
    }
    public int NativeDelayedCachedBlockCount
    {
        get { lock (_portableGate) return _portableFrontend?.DelayedCachedCount ?? 0; }
    }

    // No separate ROM-specialized recipe or cache remains in this backend.
    public long NativeStableBlockBuildCount => 0;
    public long NativeStableBlockReuseCount => 0;

    private void RecordPortableCold(ushort opcode)
    {
        if (!_portableProfiling) return;
        var rows = _portableFallbacks ??= [];
        rows.TryGetValue(opcode, out long count);
        rows[opcode] = count + 1;
    }

    public void EnableNativeProfiling(bool enabled)
    {
        lock (_portableGate)
        {
            EnsurePortableAlive();
            if (_portableRunDepth != 0 || _portableExecutionDepth != 0)
                throw new InvalidOperationException(M68000NativeConstants.StateError);
            _portableFrontend?.EnableTiming(enabled);
            _portableProfiling = enabled;
            _portableFallbacks = enabled ? [] : null;
            _portableBoundaryExits = 0;
            _portableRetiredColdTicks = 0;
            _portableNestedColdTicks = 0;
            _portableRetiredDiagnostics = _portableRetiredDiagnostics with
            {
                TotalTicks = 0, CompilationTicks = 0, ExecutionTicks = 0, UniqueBuildAddresses = 0
            };
        }
    }

    public Cpu68000NativeProfile GetNativeProfile()
    {
        lock (_portableGate)
        {
            if (!_portableProfiling) return new(0, 0, 0, 0, 0, []);
            NativeDiagnostics diagnostics = CurrentPortableDiagnostics();
            long coldTicks = _portableRetiredColdTicks + (_portableFrontend?.ColdTicks ?? 0);
            long total = diagnostics.TotalTicks + _portableNestedColdTicks;
            var rows = new List<Cpu68000NativeFallback>();
            if (_portableFallbacks is not null)
            {
                foreach (var row in _portableFallbacks)
                    rows.Add(new(row.Key, M68000Metadata.Get(InstructionMap[row.Key]).ToString(), row.Value));
                rows.Sort(static (left, right) => right.Attempts.CompareTo(left.Attempts));
            }
            return new(_portableBoundaryExits, 0, 0, 0, 0, rows.ToArray(),
                total, Math.Max(0, diagnostics.TotalTicks - diagnostics.ExecutionTicks - coldTicks),
                diagnostics.CompilationTicks, diagnostics.ExecutionTicks, coldTicks + _portableNestedColdTicks);
        }
    }
}
