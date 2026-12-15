namespace RetroMediaLab.Chips.Controllers.Sega.SMPC;

public sealed partial class Smpc
{

    private void RequestNmi()
    {
        _bus.RequestMasterNmi();
    }
}
