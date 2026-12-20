using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Memory;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public sealed unsafe partial class Sh4Machine
{
    public void BindMemoryMap(ISh4MemoryMap map) => Memory.ExternalMemoryMap = map;

    public int RegisterMemoryHandler(
        Func<uint, byte>? read8, Func<uint, ushort>? read16, Func<uint, uint>? read32,
        Action<uint, byte>? write8, Action<uint, ushort>? write16, Action<uint, uint>? write32) =>
        Memory.RegisterHandler(read8, read16, read32, write8, write16, write32);

    public void MapMemoryHandler(int handler, uint start, uint end) =>
        Memory.MapHandler(handler, start, end);
    public void MapMemoryBlock(nuint address, uint start, uint end, uint mask) =>
        Memory.MapBlock(address, start, end, mask);
    public void MapMemoryBlockMirror(nuint address, uint start, uint end, uint length) =>
        Memory.MapBlockMirror(address, start, end, length);
    public void MirrorMemoryMapping(uint destination, uint source, uint count) =>
        Memory.MirrorMapping(destination, source, count);

    public bool IsMappedMemoryHandler(uint address, int handler) =>
        Memory.IsMappedHandler(address, handler);
    public uint MaximumRamSize => Memory.MaximumRamSize;

    public nuint NativeMemoryBase { get => Memory.RamBase; set => Memory.RamBase = value; }
    public nuint NativeControlBlock { get => Memory.RecompilerControlBlock; set => Memory.RecompilerControlBlock = value; }
    public RamRegion MainRamRegion => Memory.MainRam;

    public bool ReserveHostAddressSpace(nuint capacity) =>
        Memory.VirtualMemory.Initialize(ref Memory.NativeBaseStorage, ref Memory.ControlBlockStorage, capacity);

    public void AllocateNativeControlBlock()
    {
        if (NativeControlBlock != 0)
            throw new InvalidOperationException(Sh4CompilationConstants.ContextAlreadyBound);
        nuint pointer = (nuint)NativeMemory.AlignedAlloc(Sh4ContextLayout.ControlBlockSize, (nuint)Environment.SystemPageSize);
        if (pointer == 0) throw new OutOfMemoryException();
        bool adopted = false;
        try
        {
            new Sh4RecompilerControlBlock(pointer).Context = default;
            NativeControlBlock = pointer;
            adopted = true;
        }
        finally
        {
            if (!adopted) NativeMemory.AlignedFree((void*)pointer);
        }
    }

    public void BindNativeContext() => Memory.BindRecompilerContext();

    public void UnbindNativeContext() => Memory.UnbindRecompilerContext();

    public void ClearMemoryMappings() => Memory.ClearMemoryMappings();
    public void BindProtectedMemory(Sh4MemoryWriteRegion region) => Memory.ProtectedMemory = region;
    public uint GetProtectedMemoryOffset(nuint address) => Memory.GetProtectedMemoryOffset(address);
    public bool RollbackEnabled => Memory.Configuration.RollbackEnabled;
    public void HandleRamWriteAccess(nuint address) => Memory.HandleRamWriteAccess(address);
    public void NotifyInstructionWrite(uint address, uint length)
    {
        Memory.Recompiler?.NotifyCodeWrite(address, length);
    }

}
