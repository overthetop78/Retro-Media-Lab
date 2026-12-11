
namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed partial class Holly
{
    private void AicaMainInterruptChanged(bool asserted)
    {
        const uint mask = 1u << ((int)HollyInterruptId.SpuIrq & 31);
        if (((SB_ISTEXT & mask) != 0) == asserted)
            return;
        if (asserted)
            Interrupts.RaiseInterrupt(HollyInterruptId.SpuIrq);
        else
            Interrupts.CancelInterrupt(HollyInterruptId.SpuIrq);
    }
    private void ClearMapleStart() => SB_MDST = 0;

    private void ExternalInterruptChanged(HollyInterruptId interrupt, bool asserted, bool secondary)
    {
        if (interrupt == HollyInterruptId.SpuIrq)
            AicaMainInterruptChanged(asserted);
        else if (!asserted)
            Interrupts.CancelInterrupt(interrupt);
        else if (secondary)
            Interrupts.RaiseInterruptBothClx(interrupt);
        else
            Interrupts.RaiseInterrupt(interrupt);
    }
}
