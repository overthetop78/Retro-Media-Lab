using RetroMediaLab.Chips.Memory;
using RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    public RamRegion VideoRam => _graphicsModule.VideoRam;
    public unsafe byte* VideoRamPointer => _graphicsModule.VramPointer;
    public uint VideoRamSize => _graphicsModule.VramSize;
    public uint VideoRamMask => _graphicsModule.VramMask;
    public unsafe byte* GraphicsElanRam { get => _graphicsModule.Geometry.Ram; set => _graphicsModule.Geometry.Ram = value; }
    public uint GraphicsElanRamSize => _graphicsModule.Geometry.RamSize;
    public object GraphicsMemoryWriteLock => _graphicsModule.VramProtection.VramLock;
    public Action<uint, uint> PrepareGraphicsMemoryWrite => _graphicsModule.VramProtection.PrepareManagedWrite;
    public Action<uint, uint> PrepareGraphicsMemoryWriteLocked => _graphicsModule.VramProtection.PrepareManagedWriteLocked;

    public void BindGraphicsHostMemory(Action<uint, uint> protect,
        Action<uint, uint> unprotect, Func<nuint, uint> getOffset) =>
        _graphicsModule.VramProtection.BindHostMemory(protect, unprotect, getOffset);

    public void UnbindGraphicsHostMemory() => _graphicsModule.VramProtection.UnbindHostMemory();
    public bool HandleGraphicsMemoryWrite(nuint address) => _graphicsModule.VramProtection.HandleLockedWrite(address);
    public PvrFrameOutput CreateFrameOutput() => new(_graphicsModule);
}
