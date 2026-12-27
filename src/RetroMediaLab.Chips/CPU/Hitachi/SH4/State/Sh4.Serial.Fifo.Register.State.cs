namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4SerialFifoRegisters
{
    private readonly Sh4AddressSpace _memory;
    internal uint[] Registers { get; } = new uint[RegisterCount];
}
