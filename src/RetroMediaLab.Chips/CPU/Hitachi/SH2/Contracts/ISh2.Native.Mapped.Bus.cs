namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

public readonly record struct Sh2NativeReadMap(ReadOnlyMemory<nint> Pages,
    ReadOnlyMemory<byte> Control = default, ReadOnlyMemory<byte> CachePolicy = default);

public interface ISh2NativeMappedBus
{
    Sh2NativeReadMap GetNativeReadMap();
}
