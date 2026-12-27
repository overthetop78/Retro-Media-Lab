
namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public interface IHollyClock
{
    uint Frequency { get; }
    int ServiceQuantum { get; }
    int Register(int tag, System.Func<int, int, int, nint, int> callback);
    void Request(int id, int cycles);
    void Unregister(int id);
}
