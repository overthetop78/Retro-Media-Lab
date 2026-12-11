using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
    internal static Sh4MemoryWriteRegion ProtectedMemory;

    private static void PrepareManagedWrite(nuint address, uint size)
    {
        if (!OperatingSystem.IsWindows())
            return;

        uint vramOffset = GetProtectedMemoryOffset(address);
        if (vramOffset != uint.MaxValue)
        {
            ProtectedMemory.PrepareWrite(vramOffset, size);
            return;
        }
        PrepareManagedRamWrite(address, size);
    }

    private static void PrepareManagedRamWrite(nuint address, uint size)
    {
        if (!OperatingSystem.IsWindows())
            return;
#if !SH4_DYNAREC_NONE
        if (Sh4DreamcastRuntime.Configuration.DynarecEnabled)
            Sh4RecompilerDriver.Current?.BlockManager.PrepareManagedWrite(address, size);
#endif
    }

    private static void WriteManagedValue<T>(nuint address, T value) where T : unmanaged
    {
        uint offset = GetProtectedMemoryOffset(address);
        if (offset != uint.MaxValue)
        {
            lock (ProtectedMemory.WriteLock)
            {
                ProtectedMemory.PrepareWriteLocked(offset, (uint)sizeof(T));
                *(T*)address = value;
            }
        }
        else
        {
            PrepareManagedRamWrite(address, (uint)sizeof(T));
            *(T*)address = value;
        }
    }

    private static void CopyManagedMemory(nuint destination, void* source, uint size)
    {
        if (size == 0)
            return;
        uint offset = GetProtectedMemoryOffset(destination);
        if (offset != uint.MaxValue)
        {
            lock (ProtectedMemory.WriteLock)
            {
                ProtectedMemory.PrepareWriteLocked(offset, size);
                NativeMemory.Copy(source, (void*)destination, size);
            }
        }
        else
        {
            PrepareManagedRamWrite(destination, size);
            NativeMemory.Copy(source, (void*)destination, size);
        }
    }

    internal static uint GetProtectedMemoryOffset(nuint address)
    {
        if (_ramBase != 0)
        {
            nint offset = unchecked((nint)(address - _ramBase));
            if (offset < 0 || offset >= ProtectedMemory.VirtualLimit)
                return uint.MaxValue;
            if ((offset >> 24) != ProtectedMemory.VirtualPage)
                return uint.MaxValue;
            return (uint)offset & ProtectedMemory.Mask;
        }

        nuint vramOffset = Sh4VirtualMemory.Untag(address) - Sh4VirtualMemory.Untag(ProtectedMemory.Pointer);
        if (vramOffset >= ProtectedMemory.Size)
            return uint.MaxValue;
        return (uint)vramOffset;
    }

}
