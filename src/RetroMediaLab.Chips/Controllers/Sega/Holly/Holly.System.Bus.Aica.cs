using RetroMediaLab.Chips.Audio.Yamaha.AICA;

namespace RetroMediaLab.Chips.Dreamcast.Holly;

internal sealed partial class HollySystemBus
{
    private static void AicaMainInterruptChanged(bool asserted)
    {
        const uint mask = 1u << ((int)HollyInterruptId.SpuIrq & 31);
        if (((SB_ISTEXT & mask) != 0) == asserted)
            return;
        if (asserted)
            HollyInterruptController.RaiseInterrupt(HollyInterruptId.SpuIrq);
        else
            HollyInterruptController.CancelInterrupt(HollyInterruptId.SpuIrq);
    }
}
