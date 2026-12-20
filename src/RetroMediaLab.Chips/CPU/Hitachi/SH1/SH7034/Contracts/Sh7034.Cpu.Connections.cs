namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;

/// <summary>External fetch, memory timing and write notifications supplied by the board.</summary>
public sealed record Sh7034CpuConnections(
    IReadOnlyList<Func<uint, ushort>> FetchInstructions,
    Action<uint, uint> NotifyWrite,
    Func<uint, uint> ReadCacheRefill,
    Func<uint, uint, bool, int, uint> DmaAccess,
    Func<uint, int, bool> CheckWait,
    Func<int> ReadDivisionInterruptPriority,
    uint WaitAddressMask,
    uint WaitAddressValue);
