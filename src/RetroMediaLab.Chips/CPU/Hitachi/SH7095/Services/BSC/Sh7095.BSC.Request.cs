namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool _refreshPending;
    public bool RefreshPending => _refreshPending;

    private bool AutomaticRefreshEnabled => _busSlave != true && (_io[0x1ef] & 0x0c) == 0x08;

    private void RequestMemoryRefresh()
    {
        if (AutomaticRefreshEnabled) _refreshPending = true;
    }
}
