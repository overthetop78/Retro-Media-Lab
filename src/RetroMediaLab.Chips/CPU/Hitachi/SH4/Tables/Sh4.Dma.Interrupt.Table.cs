namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4DmaRegisters
{
    private static readonly Sh4InterruptId[] ChannelInterrupts =
    [
        Sh4InterruptId.DmacDmte0, Sh4InterruptId.DmacDmte1,
        Sh4InterruptId.DmacDmte2, Sh4InterruptId.DmacDmte3
    ];

}
