using Aic010Sequencer = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Services.Aic010Sequencer;
using Aic010Ecc = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Services.Aic010Ecc;
using Aic010Clocks = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Clocks.Services.Aic010Clocks;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

public sealed partial class Aic010
{
    private byte gpioControl;
    private byte gpioOutput;
    private byte gpioInputs;
    private bool branchInput;
    private byte externalDecode;

    internal Aic010Ecc Ecc { get; }
    internal Aic010Sequencer Sequencer { get; }
    public byte WriteAddressMarkControl { get; private set; }
    public byte DetectAddressMarkControl { get; private set; }
    internal Aic010Clocks Clocks { get; } = new();
}
