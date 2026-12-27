namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4TimerRegisters
{
    private static readonly Sh4InterruptId[] ChannelInterrupts =
        [Sh4InterruptId.Tmu0Tuni0, Sh4InterruptId.Tmu1Tuni1, Sh4InterruptId.Tmu2Tuni2];
}
