namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public interface IHollyInterrupt
{
    void SetPending(HollyInterruptLevel level, bool pending);
}
