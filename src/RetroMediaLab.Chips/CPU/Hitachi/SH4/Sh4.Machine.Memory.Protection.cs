namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public sealed partial class Sh4Machine
{
    public bool HandleWatchedRamWrite(nuint address) => Memory.MemoryWatch.Ram.Hit(address);

    public void ProtectWatchedRam() => Memory.MemoryWatch.Ram.Protect();

    public void UnprotectWatchedRam() => Memory.MemoryWatch.Ram.Unprotect();

    public void ResetRamWatch() => Memory.MemoryWatch.Ram.Reset();

    public void CreateMemoryMappings(ReadOnlySpan<MemoryMapping> mappings)
        => Memory.VirtualMemory.CreateMappings(mappings);

    public void ReleaseMemoryMappings() => Memory.VirtualMemory.Destroy();

    public static bool LockMemoryRegion(nuint address, nuint length)
        => Sh4VirtualMemory.LockRegion(address, length);

    public static bool UnlockMemoryRegion(nuint address, nuint length)
        => Sh4VirtualMemory.UnlockRegion(address, length);

    public static nuint UntagMemoryPointer(nuint address) => Sh4VirtualMemory.Untag(address);
}
