namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public interface IHollyInterrupt
{
    void SetPending(HollyInterruptLevel level, bool pending);
}
