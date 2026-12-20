using RetroMediaLab.Chips.Memory;
using RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    public static RamRegion VideoRam => PvrMemory.Vram;
    public static unsafe byte* VideoRamPointer => PvrMemory.VramPointer;
    public static uint VideoRamSize => PvrMemory.VramSize;
    public static uint VideoRamMask => PvrMemory.VramMask;
    public static unsafe byte* GraphicsElanRam { get => PvrMemory.ElanRam; set => PvrMemory.ElanRam = value; }
    public static uint GraphicsElanRamSize => PvrMemory.ElanRamSize;
    public static object GraphicsMemoryWriteLock => PvrMemory.ManagedWriteLock;
    public static Action<uint, uint> PrepareGraphicsMemoryWrite => PvrMemory.PrepareManagedWrite;
    public static Action<uint, uint> PrepareGraphicsMemoryWriteLocked => PvrMemory.PrepareManagedWriteLocked;

    public static void BindGraphicsHostMemory(Action<uint, uint> protect,
        Action<uint, uint> unprotect, Func<nuint, uint> getOffset) =>
        PvrMemory.BindHostMemory(protect, unprotect, getOffset);

    public static void UnbindGraphicsHostMemory() => PvrMemory.UnbindHostMemory();
    public static bool HandleGraphicsMemoryWrite(nuint address) => PvrMemory.HandleLockedWrite(address);
    public static PvrFrameOutput CreateFrameOutput() => new();
}
