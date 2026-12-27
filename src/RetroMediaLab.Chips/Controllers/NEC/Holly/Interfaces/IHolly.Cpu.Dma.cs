
namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public interface IHollyCpuDma
{
    uint[] Registers { get; }
    int Channel2ScheduleId { get; }
    bool Channel2StopRequested { get; set; }
    void BindChannel2Service(System.Func<int, int, int, nint, int>? service);
}
