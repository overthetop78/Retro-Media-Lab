namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    private static IHollyClock? _graphicsClock;
    private static Func<ulong>? _graphicsClockCycles;

    public static void GraphicsBindClock(IHollyClock clock, Func<ulong> readCycles)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(readCycles);
        _graphicsClock = clock;
        _graphicsClockCycles = readCycles;
    }

    internal static IHollyClock GraphicsClock => _graphicsClock
        ?? throw new InvalidOperationException(HollyGraphicsConstants.ClockMissing);

    internal static ulong GraphicsClockCycles() =>
        (_graphicsClockCycles ?? throw new InvalidOperationException(HollyGraphicsConstants.ClockMissing))();
}
