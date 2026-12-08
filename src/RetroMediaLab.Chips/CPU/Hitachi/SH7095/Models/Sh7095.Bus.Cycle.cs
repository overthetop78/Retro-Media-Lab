using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models;

/// <summary>One physical beat; width is the physical bus width in bytes (1, 2 or 4).
/// ByteEnable bit zero selects the lowest addressed byte, independently of data lane endianness.</summary>
public readonly record struct Sh7095BusCycle(
    uint Address,
    int Width,
    Sh7095BusCycleType Type,
    uint Data,
    ulong StartCycle,
    byte ByteEnable,
    byte SelectedAreas = 0,
    int DmaChannel = -1,
    bool DackActiveHigh = false);
