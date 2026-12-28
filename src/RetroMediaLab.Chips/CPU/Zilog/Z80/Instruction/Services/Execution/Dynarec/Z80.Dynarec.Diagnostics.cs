using System.Diagnostics;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

public sealed record CpuZ80NativeProfile(
    long TotalTicks, long CompilationTicks, long ExecutionTicks, long BusTicks,
    long Entries, long Builds, long BusAccesses, long CodeInvalidations,
    long TailInvalidations, long Evictions, int UniqueBuildAddresses,
    int CachedBlocks, CpuZ80NativeCodeChange[] Changes);

public sealed record CpuZ80NativeCodeChange(
    ushort Address, byte Expected, byte Actual, long Count);

public sealed partial class CpuZ80<TBus> where TBus : class, ICpuZ80Bus
{
    private readonly record struct NativeDiagnostics(
        long Entries, long Installations, long Retirements, int Cached,
        long TotalTicks, long CompilationTicks, long ExecutionTicks, int UniqueBuildAddresses);
    private bool _portableProfiling;
    private long _portableBusAccesses, _portableBusTicks;
    private NativeDiagnostics _portableFinalDiagnostics;

    internal IReadOnlyDictionary<string, ulong>? SnapshotNativeCounters() => _portableFrontend?.SnapshotCounters();

    private NativeDiagnostics PortableDiagnostics
        => _portableFrontend?.Diagnostics ?? _portableFinalDiagnostics;

    public long NativeBlockBuildCount => PortableDiagnostics.Installations;
    public long NativeBlockEntryCount => PortableDiagnostics.Entries;
    public long NativeBusAccessCount => _portableBusAccesses;
    public int NativeCachedBlockCount
        => _portableDisposed ? 0 : PortableDiagnostics.Cached;

    public void EnableNativeProfiling(bool enabled)
    {
        ObjectDisposedException.ThrowIf(_portableDisposed || _portableDisposePending, this);
        _portableFrontend?.EnableTiming(enabled);
        _portableProfiling = enabled;
        _portableBusTicks = 0;
    }

    public CpuZ80NativeProfile GetNativeProfile()
    {
        NativeDiagnostics d = PortableDiagnostics;
        return new(d.TotalTicks, d.CompilationTicks, d.ExecutionTicks,
            _portableBusTicks, d.Entries, d.Installations, _portableBusAccesses,
            d.Retirements, 0, 0, d.UniqueBuildAddresses,
            _portableDisposed ? 0 : d.Cached, []);
    }

    private long BeginPortableBus()
    {
        _portableBusAccesses++;
        return _portableProfiling ? Stopwatch.GetTimestamp() : 0;
    }

    private void EndPortableBus(long started)
    {
        if (_portableProfiling)
            _portableBusTicks += Stopwatch.GetTimestamp() - started;
    }

    public bool UseDynamicBlocks
    {
        get => UseDynarec;
        set => UseDynarec = value;
    }
    public long DynamicBlockBuildCount => NativeBlockBuildCount;
    public void RunDynamic(uint cycles) => RunNative(cycles);
}
