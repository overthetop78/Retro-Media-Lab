namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

/// <summary>External memory transactions and wait decoding supplied by the machine.</summary>
public sealed record Sh2ExternalBusConnections(
    Func<uint, uint> ReadCacheRefill,
    Func<uint, uint, bool, int, uint> DmaAccess,
    uint WaitAddressMask = 0,
    uint WaitAddressValue = 0);
