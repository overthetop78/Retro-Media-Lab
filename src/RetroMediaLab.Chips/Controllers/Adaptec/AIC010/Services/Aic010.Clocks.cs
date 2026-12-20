using Aic010ClockConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010ClockConstants;
using Aic010RegisterConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010RegisterConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

public sealed partial class Aic010
{
    public void ConfigureClockedBufferTransfers(bool enabled)
    {
        Sequencer.ConfigureClockedBufferTransfers(enabled);
        Clocks.ResetPhase();
    }
    public void AdvanceSystemHalfCycles(int count) => Clocks.AdvanceSystemHalfCycles(count);
    public void AdvanceReferenceHalfCycles(int count) => Clocks.AdvanceReferenceHalfCycles(count);
}
