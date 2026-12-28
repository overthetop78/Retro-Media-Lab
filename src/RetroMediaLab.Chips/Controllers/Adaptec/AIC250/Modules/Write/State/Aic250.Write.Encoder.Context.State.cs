using Aic250WriteEncoderConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Write.Constants.Aic250WriteEncoderConstants;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Write.Services;

internal sealed partial class Aic250WriteEncoder
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required uint delay { get; init; }
        public required bool previousData { get; init; }
        public required bool suppressNextClock { get; init; }
    }
}
