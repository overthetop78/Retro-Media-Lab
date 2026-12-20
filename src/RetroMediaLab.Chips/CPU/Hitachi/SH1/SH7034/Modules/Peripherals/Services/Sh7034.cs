using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
internal sealed partial class Sh7034Peripherals<TBus>(TBus externalBus, Func<bool> dmaRequest, Action clearExternalMemory, Action<int, int> sendInterrupt) where TBus : struct, ISh2Bus
{
    private byte _standbyControl;
}
