namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4InterruptControllerRegisters
{
    private readonly Sh4Interrupts _interrupts;
    internal uint[] Registers { get; } = new uint[RegisterCount];
}
