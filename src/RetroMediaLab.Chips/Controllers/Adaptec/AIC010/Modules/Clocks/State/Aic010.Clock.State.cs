using Aic010ClockConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Clocks.Constants.Aic010ClockConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Clocks.Services;

internal sealed partial class Aic010Clocks
{
    private int systemPhase;
    private int referencePhase;
    private bool pending;
    private bool requestActive;
    private int systemDivider = Aic010ClockConstants.SystemQuarterDivider;
    private int referenceDivider = Aic010ClockConstants.BitsPerByte / Aic010ClockConstants.TwoCyclesPerByte;
    private int selectedDivider = Aic010ClockConstants.SystemQuarterDivider;
    private bool outputsDriven = true;
    private bool bufferClockRequired;
    private bool peripheralStrobeRequired;

    public byte Control { get; private set; }
    public bool ReferenceSelected { get; private set; }
}
