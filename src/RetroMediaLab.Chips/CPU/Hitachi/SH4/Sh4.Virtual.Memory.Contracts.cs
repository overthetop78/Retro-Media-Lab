
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4VirtualMemory
{
    private readonly Func<string, string> _writableDataPath;

    internal Sh4VirtualMemory(Func<string, string> writableDataPath)
    {
        ArgumentNullException.ThrowIfNull(writableDataPath);
        _writableDataPath = writableDataPath;
    }

    public bool Initialize(ref nuint virtualMemoryBase, ref nuint controlBlock, nuint ramSize) =>
        OperatingSystem.IsWindows()
            ? InitializeWindows(ref virtualMemoryBase, ref controlBlock, ramSize)
            : InitializePosix(ref virtualMemoryBase, ref controlBlock, ramSize);

    internal static void ResetMemory(nuint address, uint size)
    {
        if (OperatingSystem.IsWindows())
            ResetMemoryWindows(address, size);
        else
            ResetMemoryPosix(address, size);
    }

    internal static void AllocateOnDemandPage(nuint address, uint size)
    {
        if (OperatingSystem.IsWindows())
            AllocateOnDemandPageWindows(address, size);
        else
            AllocateOnDemandPagePosix(address, size);
    }

    public void CreateMappings(ReadOnlySpan<Sh4Machine.MemoryMapping> mappings)
    {
        if (OperatingSystem.IsWindows())
            CreateMappingsWindows(mappings);
        else
            CreateMappingsPosix(mappings);
    }

    public void Destroy()
    {
        if (OperatingSystem.IsWindows())
            DestroyWindows();
        else
            DestroyPosix();
    }

    public static nuint Untag(nuint address)
    {
        if (OperatingSystem.IsAndroid() && RuntimeInformation.ProcessArchitecture == Architecture.Arm64)
            return (nuint)((ulong)address & 0x00ffffffffffffffUL);
        return address;
    }

    public static bool LockRegion(nuint address, nuint length) =>
        OperatingSystem.IsWindows() ? LockRegionWindows(address, length) : LockRegionPosix(address, length);

    public static bool UnlockRegion(nuint address, nuint length) =>
        OperatingSystem.IsWindows() ? UnlockRegionWindows(address, length) : UnlockRegionPosix(address, length);

}
