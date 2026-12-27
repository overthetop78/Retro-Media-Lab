
namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4DmaRegisters
{
    private readonly Sh4AddressSpace _memory;
    private readonly Sh4Interrupts _interrupts;
    internal uint[] Registers { get; } = new uint[RegisterCount];
    internal int Channel2ScheduleId { get; private set; } = -1;
    internal bool Channel2StopRequested { get; set; }
    internal System.Func<int, int, int, nint, int>? Channel2Service { get; set; }

}
