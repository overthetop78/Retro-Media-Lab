using RetroMediaLab.Chips.Common.Timing;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public readonly struct Sh4DmaPort
{
    private readonly Sh4DmaRegisters _registers;

    internal Sh4DmaPort(Sh4DmaRegisters registers) => _registers = registers;

    public uint[] Registers => _registers.Registers;
    public int Channel2ScheduleId => _registers.Channel2ScheduleId;
    public bool Channel2StopRequested
    {
        get => _registers.Channel2StopRequested;
        set => _registers.Channel2StopRequested = value;
    }

    public void BindChannel2Service(ChipSchedulerCallback? service) =>
        _registers.Channel2Service = service;
}
