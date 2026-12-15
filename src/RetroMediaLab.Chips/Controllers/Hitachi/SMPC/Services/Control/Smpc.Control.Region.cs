namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{
    public SmpcRegion RegionId => _state.RegionId;
    public void SetRegion(SmpcRegion region) => _state.RegionId = region;
}
