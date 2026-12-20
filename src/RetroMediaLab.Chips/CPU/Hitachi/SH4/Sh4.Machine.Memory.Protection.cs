namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public static partial class Sh4Machine
{
    public static bool HandleWatchedRamWrite(nuint address) => Sh4MemoryWatch.Ram.Hit(address);

    public static void ProtectWatchedRam() => Sh4MemoryWatch.Ram.Protect();

    public static void UnprotectWatchedRam() => Sh4MemoryWatch.Ram.Unprotect();

    public static void ResetRamWatch() => Sh4MemoryWatch.Ram.Reset();

    public static void CreateMemoryMappings(ReadOnlySpan<MemoryMapping> mappings)
        => Sh4VirtualMemory.CreateMappings(mappings);

    public static void ReleaseMemoryMappings() => Sh4VirtualMemory.Destroy();

    public static bool LockMemoryRegion(nuint address, nuint length)
        => Sh4VirtualMemory.LockRegion(address, length);

    public static bool UnlockMemoryRegion(nuint address, nuint length)
        => Sh4VirtualMemory.UnlockRegion(address, length);

    public static nuint UntagMemoryPointer(nuint address) => Sh4VirtualMemory.Untag(address);
}
