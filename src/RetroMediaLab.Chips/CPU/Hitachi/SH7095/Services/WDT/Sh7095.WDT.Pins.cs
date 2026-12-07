namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private ulong _watchdogReleaseAt;
    /// <summary>Logical assertion of WDTOVF; pulse width is 128 system clocks.</summary>
    public bool WatchdogOverflowActive => _watchdogReleaseAt != 0;
    public Action<bool>? WatchdogOverflowChanged { get; set; }

    private void AssertWatchdogOverflow()
    {
        bool wasActive = _watchdogReleaseAt != 0;
        _watchdogReleaseAt = Ticks + 128;
        if (!wasActive) WatchdogOverflowChanged?.Invoke(true);
    }
}
