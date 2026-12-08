namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models;

/// <summary>Electrical DACK level at a rising or falling CKIO edge in the SH7095 clock domain.</summary>
public readonly record struct Sh7095DmaSignal(int Channel, bool High, ulong Cycle, bool FallingEdge);
