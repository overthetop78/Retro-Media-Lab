using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Memory;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public static unsafe partial class Sh4Machine
{
    public static void BindMemoryMap(ISh4MemoryMap map) => Memory.ExternalMemoryMap = map;

    public static int RegisterMemoryHandler(
        Func<uint, byte> read8, Func<uint, ushort> read16, Func<uint, uint> read32,
        Action<uint, byte> write8, Action<uint, ushort> write16, Action<uint, uint> write32) =>
        Memory.RegisterHandler(read8, read16, read32, write8, write16, write32);

    public static void MapMemoryHandler(int handler, uint start, uint end) =>
        Memory.MapHandler(handler, start, end);

    public static bool IsMappedMemoryHandler(uint address, int handler) =>
        Sh4AddressSpace.IsMappedHandler(address, handler);
    public static uint MaximumRamSize => Memory.MaximumRamSize;

    public static nuint NativeMemoryBase { get => Memory.RamBase; set => Memory.RamBase = value; }
    public static nuint NativeControlBlock { get => Memory.RecompilerControlBlock; set => Memory.RecompilerControlBlock = value; }
    public static RamRegion MainRamRegion => Sh4AddressSpace.MainRam;

    public static bool ReserveHostAddressSpace(nuint capacity) =>
        Sh4VirtualMemory.Initialize(ref Sh4AddressSpace.NativeBaseStorage, ref Sh4AddressSpace.ControlBlockStorage, capacity);

    public static void AllocateNativeControlBlock()
    {
        NativeControlBlock = (nuint)NativeMemory.AlignedAlloc(Sh4ContextLayout.ControlBlockSize, (nuint)Environment.SystemPageSize);
        var controlBlock = new Sh4RecompilerControlBlock(NativeControlBlock);
#if !SH4_DYNAREC_NONE
        Sh4RecompilerDriver.FillAddressSpaceBlockPointers(controlBlock.BlockPointers);
#endif
        controlBlock.Context = default;
    }

    public static void BindNativeContext() => Memory.BindRecompilerContext();

    public static void UnbindNativeContext()
    {
        Sh4Context.ExchangeActive(null);
        Memory.RecompilerContext.BindNativeAddress(0);
    }

    public static void ClearMemoryMappings() => Sh4AddressSpace.ClearMemoryMappings();
    public static void BindProtectedMemory(Sh4MemoryWriteRegion region) => Sh4AddressSpace.ProtectedMemory = region;
    public static uint GetProtectedMemoryOffset(nuint address) => Sh4AddressSpace.GetProtectedMemoryOffset(address);
    public static bool RollbackEnabled => Sh4Configuration.RollbackEnabled;
    public static void HandleRamWriteAccess(nuint address) => Sh4BlockManager.HandleRamWriteAccess(address);
}
