namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

/// <summary>Contiguous, live data stored as host-order 16-bit words. Reads have
/// no side effects or wait states. The owner keeps the view valid while mapped.</summary>
public readonly record struct Sh2WordReadRegion(uint Start, ReadOnlyMemory<byte> Memory)
{
    private Memory<byte> RamStorage { get; init; }

    /// <summary>The owner grants zero-wait stores with no bus, observer or
    /// code tracking side effects. Aliases must expose the same live bytes.</summary>
    public static Sh2WordReadRegion Ram(uint start, Memory<byte> storage)
        => new(start, storage) { RamStorage = storage };

    internal Memory<byte> WritableMemory
        => Memory.Equals((ReadOnlyMemory<byte>)RamStorage) ? RamStorage : default;
}

public readonly record struct Sh2NativeReadMap(ReadOnlyMemory<nint> Pages,
    ReadOnlyMemory<byte> Control = default, ReadOnlyMemory<byte> CachePolicy = default)
{
    public ReadOnlyMemory<Sh2WordReadRegion> WordRegions { get; init; }

    /// <summary>Successful zero-wait instruction windows retain their backing until
    /// invalidation. Contents can still change and must be checked before dispatch.</summary>
    public bool StableInstructionWindows { get; init; }
}

public interface ISh2NativeMappedBus
{
    Sh2NativeReadMap GetNativeReadMap();
}
