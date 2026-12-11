namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public readonly record struct Sh4MemoryWriteRegion(
    nuint Pointer,
    uint Size,
    uint Mask,
    uint VirtualLimit,
    uint VirtualPage,
    object WriteLock,
    Action<uint, uint> PrepareWrite,
    Action<uint, uint> PrepareWriteLocked);
