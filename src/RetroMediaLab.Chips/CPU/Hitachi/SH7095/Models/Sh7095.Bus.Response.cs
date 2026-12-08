namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models;

/// <summary>Data sampled at the completed physical beat, right aligned, highest addressed byte in the low lane.</summary>
public readonly record struct Sh7095BusResponse(uint Data);
