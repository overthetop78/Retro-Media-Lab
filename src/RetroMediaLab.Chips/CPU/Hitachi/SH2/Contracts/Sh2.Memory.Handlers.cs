namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

/// <summary>External memory operations supplied and owned by the board.</summary>
public readonly record struct Sh2MemoryHandlers(
    Func<uint, byte> ReadByte,
    Action<uint, byte> WriteByte,
    Func<uint, ushort> ReadWord,
    Action<uint, ushort> WriteWord,
    Func<uint, uint> ReadLong,
    Action<uint, uint> WriteLong);
