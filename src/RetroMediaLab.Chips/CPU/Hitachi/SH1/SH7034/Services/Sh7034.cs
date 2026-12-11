using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Services;
public sealed partial class Sh7034<TBus>(TBus externalBus, Func<bool> dmaRequest, Action clearExternalMemory, Action<int, int> sendInterrupt) : ISh7034 where TBus : struct, ISh2Bus
{
    private byte _standbyControl;
}
