namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{

    private void RequestNmi()
    {
        _bus.RequestMasterNmi();
    }
}
