namespace RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Contracts;

public readonly record struct Mc6847SignalLayout(
    int HalfClocksPerClock,
    int ActiveHalfClockStart,
    int ActiveLineStart,
    int FieldSyncStart,
    int GraphicsModeShift);
