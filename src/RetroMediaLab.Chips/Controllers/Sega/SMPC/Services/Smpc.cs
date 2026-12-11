

namespace RetroMediaLab.Chips.Controllers.Sega.SMPC;


public sealed partial class Smpc
{

    private readonly Connections _connections;
    private readonly SmpcState _state = new();
    private bool _intbackWaitForLine;

    public Smpc(Connections connections, SmpcState.Region region, bool clockSync, uint baseTime)
    {
        _connections = connections;
        _state.RegionSetting = region;
        _state.RegionId = region;
        _state.ClockSync = clockSync;
        _state.BaseTime = baseTime != 0 ? baseTime : unchecked((uint)DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    }
}
