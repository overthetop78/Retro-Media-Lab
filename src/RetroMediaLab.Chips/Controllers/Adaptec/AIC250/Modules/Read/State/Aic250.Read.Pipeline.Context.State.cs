using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Constants;
using Aic250ReadPipelineContextConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Constants.Aic250ReadPipelineContextConstants;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Services;

internal sealed partial class Aic250ReadPipeline
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required uint pipeline { get; init; }
    }
}
