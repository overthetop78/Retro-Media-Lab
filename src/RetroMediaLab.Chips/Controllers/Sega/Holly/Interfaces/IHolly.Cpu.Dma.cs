using RetroMediaLab.Chips.Common.Timing;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public interface IHollyCpuDma
{
    uint[] Registers { get; }
    int Channel2ScheduleId { get; }
    bool Channel2StopRequested { get; set; }
    void BindChannel2Service(ChipSchedulerCallback? service);
}
