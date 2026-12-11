using RetroMediaLab.Chips.Common.Timing;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public interface IHollyClock
{
    uint Frequency { get; }
    int ServiceQuantum { get; }
    int Register(int tag, ChipSchedulerCallback callback);
    void Request(int id, int cycles);
    void Unregister(int id);
}
