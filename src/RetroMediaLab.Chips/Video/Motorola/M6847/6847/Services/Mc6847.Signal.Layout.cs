using RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Contracts;
using RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Constants;

namespace RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services;

public sealed partial class Mc6847
{
    public static Mc6847SignalLayout SignalLayout { get; } = new(
        Mc6847Constants.HalfClocksPerClock,
        Mc6847Constants.ActiveHalfClockStart,
        Mc6847Constants.ActiveLineStart,
        Mc6847Constants.FieldSyncStart,
        Mc6847Constants.GraphicsModeShift);
}
