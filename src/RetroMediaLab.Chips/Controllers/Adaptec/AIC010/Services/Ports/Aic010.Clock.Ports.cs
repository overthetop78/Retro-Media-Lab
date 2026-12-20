namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

public sealed partial class Aic010
{
    public bool ClockTransferPending => Clocks.TransferPending;
    public bool? ClockB => Clocks.ClockB;
    public event Action? BufferClockFell
    {
        add => Clocks.BufferClockFell += value;
        remove => Clocks.BufferClockFell -= value;
    }

    public void SelectReferenceClock(bool selected) => Clocks.SelectReference(selected);
    public void SetBufferClockRequired(bool required, bool peripheralStrobe)
        => Clocks.SetBufferClockRequired(required, peripheralStrobe);

    public void AdvanceSystemHalfCycles(long count) => Clocks.AdvanceSystemHalfCycles(count);
}
