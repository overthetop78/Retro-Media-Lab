using RetroMediaLab.Chips.Common.Registers;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

internal sealed partial class HollyRegisters : RegisterBank
{
    private readonly Holly _holly;

    internal HollyRegisters(Holly holly) : base(HollyBusConstants.RegisterWordCount, HollyBusConstants.RegisterAddressMask, Holly.SB_BASE)
    {
        _holly = holly;
    }
}
