namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4TimerRegisters
{
    private readonly uint[] _shift = new uint[3];
    private readonly ulong[] _mask = new ulong[3];
    private readonly uint[] _oldMode = [0xFFFF, 0xFFFF, 0xFFFF];
    private readonly int[] _schedulerIds = [-1, -1, -1];
    internal ReadOnlySpan<int> SchedulerIds => _schedulerIds;
    private readonly long[] _channelBase = new long[3];
    private Sh4Context _context = null!;
    private Sh4Scheduler _scheduler = null!;
    private Sh4Interrupts _interrupts = null!;

    internal uint[] Registers { get; } = new uint[RegisterCount];
}
