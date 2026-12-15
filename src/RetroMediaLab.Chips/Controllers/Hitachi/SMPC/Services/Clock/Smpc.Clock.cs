namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{
    public void ChangeClock352() => ChangeClock(true);
    public void ChangeClock320() => ChangeClock(false);

    private void ChangeClock(bool highDotClock)
    {
        _state.SlaveRunning = false;
        _state.SoundReset = 0;
        _state.DotSelect = (byte)(highDotClock ? 1 : 0);
        _bus.RequestClockChange(highDotClock);
        _bus.RequestMasterNmi();
    }
}
