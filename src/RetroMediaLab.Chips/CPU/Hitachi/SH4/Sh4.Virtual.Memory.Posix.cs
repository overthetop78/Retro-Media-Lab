using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4VirtualMemory
{
    private const int PosixNone = 0;
    private const int PosixRead = 1;
    private const int PosixWrite = 2;
    private const int PosixExec = 4;
    private const int PosixShared = 1;
    private const int PosixPrivate = 2;
    private const int PosixFixed = 0x10;
    private const int PosixJit = 0x800;
    private const int PosixReadWrite = 2;
    private const int PosixDontNeed = 4;
    private static readonly nuint PosixFailed = unchecked((nuint)(-1));
    private static bool PosixApple => OperatingSystem.IsMacOS() || OperatingSystem.IsIOS()
        || OperatingSystem.IsTvOS() || OperatingSystem.IsMacCatalyst();
    private static bool PosixBsd => PosixApple || OperatingSystem.IsFreeBSD()
        || RuntimeInformation.IsOSPlatform(OpenBsdPlatform) || RuntimeInformation.IsOSPlatform(NetBsdPlatform);
    private static int PosixAnonymous => PosixBsd ? 0x1000 : 0x20;
    private static int PosixNoSync => OperatingSystem.IsFreeBSD() ? 0x0800 : 0;
    private static int PosixCreate => PosixBsd ? 0x0200 : 0x0040;
    private static int PosixExclusive => PosixBsd ? 0x0800 : 0x0080;
    private static int PosixTruncate => PosixBsd ? 0x0400 : 0x0200;
    private static nuint PosixPageMask => (nuint)(OperatingSystem.IsIOS() || OperatingSystem.IsTvOS() ? 16384 : 4096) - 1;

    private static int CreateAshmemRegion(string name, nuint size)
    {
        int fd = -1;
        if (NativeLibrary.TryLoad("libandroid.so", out nint library))
        {
            try
            {
                if (NativeLibrary.TryGetExport(library, "ASharedMemory_create", out nint entry))
                {
                    nint nativeName = Marshal.StringToCoTaskMemUTF8(name);
                    try
                    {
                        var create = (delegate* unmanaged<byte*, nuint, int>)entry;
                        fd = create((byte*)nativeName, size);
                        if (fd < 0)
                            Trace.TraceWarning($"ASharedMemory_create failed: errno {PosixErrno()}");
                    }
                    finally
                    {
                        Marshal.FreeCoTaskMem(nativeName);
                    }
                }
            }
            finally
            {
                NativeLibrary.Free(library);
            }
        }

        if (fd < 0)
        {
            fd = PosixOpen("/dev/ashmem", PosixReadWrite, 0);
            nuint setSize = (nuint)(0x40007703 | (IntPtr.Size << 16));
            if (fd >= 0 && PosixIoctl(fd, setSize, size) < 0)
            {
                PosixClose(fd);
                fd = -1;
            }
        }
        return fd;
    }

    private static bool LockRegionPosix(nuint start, nuint length)
    {
        nuint inPage = start & PosixPageMask;
        if (PosixProtect(start - inPage, length + inPage, PosixRead) != 0)
            Sh4HostRuntime.Die("mprotect failed...");
        return true;
    }

    private static bool UnlockRegionPosix(nuint start, nuint length)
    {
        nuint inPage = start & PosixPageMask;
        if (PosixProtect(start - inPage, length + inPage, PosixRead | PosixWrite) != 0)
            Sh4HostRuntime.Die("mprotect  failed...");
        return true;
    }

    private static nuint ReservePosixRegion(nuint start, nuint length)
    {
        nuint pointer = PosixMap(start, length, PosixNone, PosixPrivate | PosixAnonymous, -1, 0);
        if (pointer == PosixFailed)
        {
            PosixPerror("mmap");
            return 0;
        }
        return pointer;
    }

    private static bool ReleasePosixRegion(nuint start, nuint length)
    {
        return PosixUnmap(start, length) == 0;
    }

    private static nuint MapPosixRegionFile(int file, nuint destination, nuint length, nuint offset, bool readWrite)
    {
        int flags = PosixShared | PosixNoSync | (destination != 0 ? PosixFixed : 0);
        nuint pointer = PosixMap(destination, length, PosixRead | (readWrite ? PosixWrite : 0), flags, file, (long)offset);
        if (pointer == PosixFailed)
        {
            PosixPerror("mmap");
            return 0;
        }
        return pointer;
    }

    private int AllocatePosixSharedFileMemory(uint size)
    {
        int fd = -1;
        if (OperatingSystem.IsAndroid())
        {
            fd = CreateAshmemRegion("RAM", size);
        }
        else
        {
            string allocationName = "dcnzorz_mem_" + Guid.NewGuid().ToString("N");
            if (!PosixApple)
            {
                string sharedName = "/" + allocationName;
                fd = PosixShmOpen(sharedName, PosixCreate | PosixExclusive | PosixReadWrite, 0x180);
                if (fd >= 0) PosixShmUnlink(sharedName);
            }
            if (fd < 0)
            {
                string path = _writableDataPath(allocationName);
                fd = PosixOpen(path, PosixCreate | PosixExclusive | PosixReadWrite, 0x1ff);
                if (fd >= 0) PosixUnlink(path);
            }
            if (fd >= 0 && PosixSetLength(fd, size) != 0)
            {
                PosixClose(fd);
                fd = -1;
            }
        }

        if (fd < 0)
            Trace.TraceWarning($"Virtual memory file allocation failed: errno {Marshal.GetLastPInvokeError()}");
        return fd;
    }

    private int _posixVirtualMemoryFile = -1;
    private nuint _posixReservedBase;
    private nuint _posixReservedSize;
    private nuint _posixRamBase;

    private bool InitializePosix(ref nuint virtualMemoryBase, ref nuint controlBlock, nuint ramSize)
    {
        _posixVirtualMemoryFile = AllocatePosixSharedFileMemory((uint)ramSize);
        if (_posixVirtualMemoryFile < 0)
            return false;

        nuint controlBlockSize = Sh4ContextLayout.ControlBlockSize;
        _posixReservedSize = 512 * 1024 * 1024 + controlBlockSize + 8 * 1024 * 1024 + 0x10000;
        _posixReservedBase = ReservePosixRegion(0, _posixReservedSize);
        if (_posixReservedBase == 0)
        {
            PosixClose(_posixVirtualMemoryFile);
            _posixVirtualMemoryFile = -1;
            return false;
        }

        nuint pointer = (_posixReservedBase + 0x10000 - 1) & ~(nuint)0xffff;
        controlBlock = pointer;
        virtualMemoryBase = pointer + controlBlockSize;
        _posixRamBase = virtualMemoryBase;
        UnlockRegionPosix(pointer, controlBlockSize);
        return true;
    }

    private void DestroyPosix()
    {
        if (_posixReservedBase != 0)
        {
            ReleasePosixRegion(_posixReservedBase, _posixReservedSize);
            _posixReservedBase = 0;
        }
        if (_posixVirtualMemoryFile >= 0)
        {
            PosixClose(_posixVirtualMemoryFile);
            _posixVirtualMemoryFile = -1;
        }
    }

    private static void ResetMemoryPosix(nuint address, uint size)
    {
        PosixProtect(address, size, PosixNone);
        PosixAdvise(address, size, PosixDontNeed);
        if (OperatingSystem.IsLinux() || OperatingSystem.IsAndroid())
            PosixAdvise(address, size, 9);
        else if (PosixBsd)
            PosixAdvise(address, size, 5);
    }

    private static void AllocateOnDemandPagePosix(nuint address, uint size)
    {
        bool unlocked = UnlockRegionPosix(address, size);
        Sh4HostRuntime.Verify(unlocked);
    }

    private void CreateMappingsPosix(ReadOnlySpan<Sh4Machine.MemoryMapping> mappings)
    {
        for (int i = 0; i < mappings.Length; i++)
        {
            ref readonly Sh4Machine.MemoryMapping mapping = ref mappings[i];
            if (mapping.MemorySize == 0)
                continue;

            ulong addressRangeSize = mapping.EndAddress - mapping.StartAddress;
            uint mirrors = (uint)(addressRangeSize / mapping.MemorySize);
            Sh4HostRuntime.Verify(addressRangeSize % mapping.MemorySize == 0 && mirrors >= 1);
            for (uint j = 0; j < mirrors; j++)
            {
                ulong offset = mapping.StartAddress + j * mapping.MemorySize;
                nuint pointer = MapPosixRegionFile(_posixVirtualMemoryFile, _posixRamBase + (nuint)offset,
                    (nuint)mapping.MemorySize, (nuint)mapping.MemoryOffset, mapping.AllowWrites);
                Sh4HostRuntime.Verify(pointer != 0);
            }
        }
    }

    [DllImport("libc", EntryPoint = "mmap", SetLastError = true)]
    private static extern nuint PosixMap(nuint start, nuint length, int protection, int flags, int fd, long offset);

    [DllImport("libc", EntryPoint = "munmap", SetLastError = true)]
    private static extern int PosixUnmap(nuint address, nuint length);

    [DllImport("libc", EntryPoint = "mprotect", SetLastError = true)]
    private static extern int PosixProtect(nuint address, nuint length, int protection);

    [DllImport("libc", EntryPoint = "madvise", SetLastError = true)]
    private static extern int PosixAdvise(nuint address, nuint length, int advice);

    [DllImport("libc", EntryPoint = "open", SetLastError = true)]
    private static extern int PosixOpen([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags, uint mode);

    [DllImport("libc", EntryPoint = "close", SetLastError = true)]
    private static extern int PosixClose(int fd);

    [DllImport("libc", EntryPoint = "ioctl", SetLastError = true)]
    private static extern int PosixIoctl(int fd, nuint request, nuint value);

    [DllImport("libc", EntryPoint = "shm_open", SetLastError = true)]
    private static extern int PosixShmOpen([MarshalAs(UnmanagedType.LPUTF8Str)] string name, int flags, uint mode);

    [DllImport("libc", EntryPoint = "shm_unlink", SetLastError = true)]
    private static extern int PosixShmUnlink([MarshalAs(UnmanagedType.LPUTF8Str)] string name);

    [DllImport("libc", EntryPoint = "unlink", SetLastError = true)]
    private static extern int PosixUnlink([MarshalAs(UnmanagedType.LPUTF8Str)] string path);

    [DllImport("libc", EntryPoint = "ftruncate", SetLastError = true)]
    private static extern int PosixSetLength(int fd, long size);

    [DllImport("libc", EntryPoint = "perror")]
    private static extern void PosixPerror([MarshalAs(UnmanagedType.LPUTF8Str)] string message);

    [DllImport("libc", EntryPoint = "__errno")]
    private static extern int* PosixErrnoAddress();

    private static int PosixErrno() => *PosixErrnoAddress();

    [DllImport("libgcc_s.so.1", EntryPoint = "__clear_cache")]
    private static extern void PosixClearCache(nuint start, nuint end);

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "sys_cache_control")]
    private static extern int DarwinCacheControl(int operation, nuint start, nuint length);

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "sys_dcache_flush")]
    private static extern void DarwinDataCacheFlush(nuint start, nuint length);

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "sys_icache_invalidate")]
    private static extern void DarwinInstructionCacheInvalidate(nuint start, nuint length);
}
