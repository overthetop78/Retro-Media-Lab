using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.Common.Registers;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

internal sealed partial class HollyRegisters : RegisterBank
{
    private readonly Holly _holly;

    internal HollyRegisters(Holly holly) : base(HollyBusConstants.RegisterWordCount, HollyBusConstants.RegisterAddressMask, Holly.SB_BASE)
    {
        _holly = holly;
    }
}
