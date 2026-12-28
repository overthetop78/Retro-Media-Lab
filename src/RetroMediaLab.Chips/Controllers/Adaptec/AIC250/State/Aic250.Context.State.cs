using Aic250WriteEncoder = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Write.Services.Aic250WriteEncoder;
using Aic250ReadSynchronizer = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Services.Aic250ReadSynchronizer;
using Aic250ReadPipeline = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Services.Aic250ReadPipeline;
using Aic250ContextConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants.Aic250ContextConstants;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Services;

public sealed partial class Aic250
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required byte[] ReadSynchronizer { get; init; }
        public required byte[] ReadPipeline { get; init; }
        public required byte[] WriteEncoder { get; init; }
    }
}
