namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4TimerRegisters
{
    private const uint StartAddress = 0xFFD80004;
    private const uint ReloadAddress = 0xFFD80008;
    private const uint CounterAddress = 0xFFD8000C;
    private const uint ControlAddress = 0xFFD80010;
    private const uint ChannelStride = 12;
    private const uint Underflow = 0x100;
    private const uint UnderflowInterruptEnable = 0x20;

    private const int RegisterCount = 12;
    private const uint AddressMask = byte.MaxValue;
    private const uint AlignmentMask = sizeof(uint) - 1;
    private const string InvalidRead = "{0}:{1}<{2}> {3:x}";
    private const string InvalidWrite = "{0}:{1}<{2}> {3:x} = {4:x}";
}
