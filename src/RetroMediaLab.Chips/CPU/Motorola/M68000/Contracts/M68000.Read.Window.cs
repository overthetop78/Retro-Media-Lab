namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

/// <summary>A side-effect-free read window owned and kept alive by the bus owner.</summary>
/// <param name="Start">First logical address in the window.</param>
/// <param name="Length">Number of logical bytes covered before returning to bus callbacks.</param>
/// <param name="Memory">Backing bytes, borrowed for the active execution slice.</param>
/// <param name="MirrorMask">Mask applied to the offset within the logical window.</param>
/// <param name="WordSwapped">Whether adjacent backing bytes are swapped on little-endian hosts.</param>
public readonly record struct M68000ReadWindow(
    uint Start,
    uint Length,
    ReadOnlyMemory<byte> Memory,
    uint MirrorMask,
    bool WordSwapped);
