using Aic010Sequencer = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Services.Aic010Sequencer;
using Aic010Ecc = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Services.Aic010Ecc;
using Aic010Clocks = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Clocks.Services.Aic010Clocks;
using Aic010ContextConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010ContextConstants;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

public sealed partial class Aic010
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required byte gpioControl { get; init; }
        public required byte gpioOutput { get; init; }
        public required byte gpioInputs { get; init; }
        public required bool branchInput { get; init; }
        public required byte externalDecode { get; init; }
        public required byte[] Ecc { get; init; }
        public required byte[] Sequencer { get; init; }
        public required byte WriteAddressMarkControl { get; init; }
        public required byte DetectAddressMarkControl { get; init; }
        public required byte[] Clocks { get; init; }
    }
}
