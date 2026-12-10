namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services;

public sealed partial class Upc82C711
{
    public const int CrystalClockFrequency = 24_000_000;
    private ulong _crystalTicks;
    public ulong CrystalTicks => _crystalTicks;
    public int FloppyClockDivider => _rateControl switch
    {
        1 => _driveTypeHigh ? 5 : 6,
        2 => 6,
        _ => 3
    };
    public int FloppyClockFrequency => CrystalClockFrequency / FloppyClockDivider;
    /// <summary>Crystal ticks until the next event; the NEC child exposes core clock ticks.</summary>
    public long NextEventTicks
    {
        get
        {
            long clocks = Floppy.NextEventTicks;
            int divider = FloppyClockDivider;
            if (clocks > long.MaxValue / divider) return long.MaxValue;
            return Math.Max(1, clocks * divider - (long)(_crystalTicks % (uint)divider));
        }
    }
    /// <summary>Advance the external 24 MHz crystal; no per-crystal-cycle loop is required.</summary>
    public void Advance(int ticks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ticks);
        int divider = FloppyClockDivider;
        int coreTicks = (int)(((long)(_crystalTicks % (uint)divider) + ticks) / divider);
        _crystalTicks += (uint)ticks;
        Floppy.Advance(coreTicks);
    }
}
