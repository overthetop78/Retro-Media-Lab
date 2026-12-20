using RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

/// <summary>Memory and peripheral routes supplied by the machine for SH-1 execution.</summary>
public sealed record Sh1BusConnections(
    Func<uint, byte> Read8,
    Func<uint, ushort> Read16,
    Func<uint, uint> Read32,
    Action<uint, byte> Write8,
    Action<uint, ushort> Write16,
    Action<uint, uint> Write32,
    Action<int> ExecuteDma,
    Action<int, ISerialDevice> RunOnchipCycles);
