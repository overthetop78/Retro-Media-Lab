using Aic010ClockConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Clocks.Constants.Aic010ClockConstants;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Clocks.Services;

internal sealed partial class Aic010Clocks
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required int systemPhase { get; init; }
        public required int referencePhase { get; init; }
        public required bool pending { get; init; }
        public required bool requestActive { get; init; }
        public required int systemDivider { get; init; }
        public required int referenceDivider { get; init; }
        public required int selectedDivider { get; init; }
        public required bool outputsDriven { get; init; }
        public required bool bufferClockRequired { get; init; }
        public required bool peripheralStrobeRequired { get; init; }
        public required byte Control { get; init; }
        public required bool ReferenceSelected { get; init; }
    }
}
