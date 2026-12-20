using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Memory;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4AddressSpace
{
    internal static readonly RamRegion MainRam = new();

    private static Func<uint, byte> _readMemory8 = null!;
    private static Func<uint, ushort> _readMemory16 = null!;
    private static Func<uint, ushort> _readInstruction16 = null!;
    private static Func<uint, uint> _readMemory32 = null!;
    private static Func<uint, ulong> _readMemory64 = null!;

    private static Action<uint, byte> _writeMemory8 = null!;
    private static Action<uint, ushort> _writeMemory16 = null!;
    private static Action<uint, uint> _writeMemory32 = null!;
    private static Action<uint, ulong> _writeMemory64 = null!;

    internal void MapDefaultMemory()
    {
        InitializeAddressMap();

        ExternalMemoryMap.InitializeMap();
        for (uint region = 0; region < 8; region++)
            ExternalMemoryMap.Map(region << 5);
        MapInternalRam();
        MapP4();
    }

    internal void InitializeMemory()
    {
        ExternalMemoryMap.Initialize();
        InitializeMemoryMappedRegisters();
    }

    internal void ResetMemory(bool hard)
    {
        ExternalMemoryMap.Reset(hard);
        ResetMemoryMappedRegisters(hard);
    }

    internal void TerminateMemory()
    {
        try
        {
            TerminateMemoryMappedRegisters();
        }
        finally
        {
            try
            {
                ExternalMemoryMap.Terminate();
            }
            finally
            {
                TerminateAddressMap();
            }
        }
    }

    internal unsafe void CopyBlockWithoutMmu(uint destination, uint source, uint size)
    {
        while (size != 0)
        {
            nuint sourcePointer = GetBlockMapping(source, out uint sourceBytes);
            nuint destinationPointer = GetBlockMapping(destination, out uint destinationBytes);
            uint length = Math.Min(size, Math.Min(sourceBytes, destinationBytes));
            if (sourcePointer != 0)
            {
                if (destinationPointer != 0)
                {
                    CopyManagedMemory(destinationPointer, (void*)sourcePointer, length);
                }
                else
                    WriteBlockWithoutMmu(destination, (uint*)sourcePointer, length);
            }
            else
            {
                uint i = 0;
                for (; length - i >= 4; i += 4)
                    Write32WithoutMmu(unchecked(destination + i), Read32WithoutMmu(unchecked(source + i)));
                if (length - i >= 2)
                {
                    Write16WithoutMmu(unchecked(destination + i), Read16(unchecked(source + i)));
                    i += 2;
                }
                if (i < length)
                    Write8WithoutMmu(unchecked(destination + i), Read8WithoutMmu(unchecked(source + i)));
            }

            source = unchecked(source + length);
            destination = unchecked(destination + length);
            size -= length;
        }
    }

    internal unsafe void WriteBlockWithoutMmu(uint destination, uint* source, uint size)
    {
        byte* data = (byte*)source;
        while (size != 0)
        {
            nuint pointer = GetBlockMapping(destination, out uint contiguousBytes);
            uint length = Math.Min(size, contiguousBytes);
            if (pointer != 0)
            {
                CopyManagedMemory(pointer, data, length);
            }
            else
            {
                uint offset = 0;
                for (; length - offset >= 4; offset += 4)
                    Write32WithoutMmu(destination + offset, Unsafe.ReadUnaligned<uint>(data + offset));
                if (length - offset >= 2)
                {
                    Write16WithoutMmu(destination + offset, Unsafe.ReadUnaligned<ushort>(data + offset));
                    offset += 2;
                }
                if (offset < length)
                    Write8WithoutMmu(destination + offset, data[offset]);
            }

            destination = unchecked(destination + length);
            data += length;
            size -= length;
        }
    }

    internal unsafe void WriteStoreQueueWithoutMmu(uint destination, ReadOnlySpan<byte> source)
    {
        byte* destinationPointer = GetWritableMemoryPointer(destination, Sh4ContextLayout.StoreQueueSize);
        fixed (byte* sourcePointer = source)
        {
            if (destinationPointer != null)
            {
                NativeMemory.Copy(sourcePointer, destinationPointer, Sh4ContextLayout.StoreQueueSize);
            }
            else
            {
                for (uint i = 0; i < Sh4ContextLayout.StoreQueueSize; i += 4)
                    Write32WithoutMmu(destination + i, *(uint*)&sourcePointer[i]);
            }
        }
    }

    internal unsafe byte* GetWritableMemoryPointer(uint address, uint size)
    {
        byte* pointer = GetMemoryPointer(address, size);
        if (pointer != null)
            PrepareManagedWrite((nuint)pointer, size);
        return pointer;
    }

    internal unsafe byte* GetMemoryPointer(uint address, uint size)
    {
        if (((address >> 29) & 7) == 7)
            return null;

        if (((address >> 26) & 7) == 3)
        {
            uint offset = address & RamMask;
            if (RamSize == 0 || offset >= RamSize || size > RamSize - offset)
                return null;
            else
                return (byte*)Unsafe.AsPointer(ref MainRam[offset]);
        }

        return null;
    }

#if SH4_STRICT_MODE
    private static bool _interpreterMemoryActive;
#endif

    internal void SetMemoryHandlers()
    {
        try
        {
    #if SH4_STRICT_MODE
            if (Configuration.DynarecEnabled && _interpreterMemoryActive)
            {
                OperandCache.WriteBackAll();
                InstructionCache.Invalidate();
            }

            if (!Configuration.DynarecEnabled)
            {
                _interpreterMemoryActive = true;
                _readInstruction16 = ReadCachedInstruction16;
                _readMemory8 = ReadCachedMemory<byte>;
                _readMemory16 = ReadCachedMemory<ushort>;
                _readMemory32 = ReadCachedMemory<uint>;
                _readMemory64 = ReadCachedMemory<ulong>;

                _writeMemory8 = WriteCachedMemory<byte>;
                _writeMemory16 = WriteCachedMemory<ushort>;
                _writeMemory32 = WriteCachedMemory<uint>;
                _writeMemory64 = WriteCachedMemory<ulong>;

                return;
            }
            _interpreterMemoryActive = false;
    #endif
            if (Mmu.Enabled)
            {
                _readInstruction16 = Mmu.ReadInstruction16;
                _readMemory8 = Mmu.ReadMemory<byte>;
                _readMemory16 = Mmu.ReadMemory<ushort>;
                _readMemory32 = Mmu.ReadMemory<uint>;
                _readMemory64 = Mmu.ReadMemory<ulong>;

                _writeMemory8 = Mmu.WriteMemory<byte>;
                _writeMemory16 = Mmu.WriteMemory<ushort>;
                _writeMemory32 = Mmu.WriteMemory<uint>;
                _writeMemory64 = Mmu.WriteMemory<ulong>;
            }
            else
            {
                _readMemory8 = Read8;
                _readMemory16 = Read16;
                _readInstruction16 = Read16;
                _readMemory32 = Read32;
                _readMemory64 = Read64;

                _writeMemory8 = Write8;
                _writeMemory16 = Write16;
                _writeMemory32 = Write32;
                _writeMemory64 = Write64;
            }

        }
        finally
        {
            Sh4RecompilerDriver? driver = Sh4RecompilerDriver.Current;
            if (driver is not null && ReferenceEquals(driver.AddressSpace, this))
                driver.RefreshFastRamMode();
        }
    }

    internal unsafe Span<byte> GetMemory(uint address, uint size)
    {
        if (size > RamSize)
            return default;

        byte* pointer = GetMemoryPointer(address, size);
        return pointer == null ? default : new Span<byte>(pointer, checked((int)size));
    }

    internal bool MemoryHandlersInitialized => _readMemory8 is not null;
}
