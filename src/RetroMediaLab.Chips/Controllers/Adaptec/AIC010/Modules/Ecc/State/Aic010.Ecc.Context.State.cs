using Aic010EccConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Constants.Aic010EccConstants;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Services;

internal sealed partial class Aic010Ecc
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required uint Taps { get; init; }
        public required uint Syndrome { get; init; }
        public required byte Control { get; init; }
        public required bool ShiftPending { get; init; }
        public required uint Polynomial { get; init; }
        public required uint VisibleMask { get; init; }
        public required uint FeedbackPolynomial { get; init; }
        public required bool DataClockEnabled { get; init; }
    }
}
