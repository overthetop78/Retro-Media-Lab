using Aic250ReadSynchronizerContextConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Constants.Aic250ReadSynchronizerContextConstants;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Services;

internal sealed partial class Aic250ReadSynchronizer
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required ushort shift { get; init; }
        public required int alternatingCells { get; init; }
        public required int count { get; init; }
        public required int oscillatorCells { get; init; }
        public required bool previousCell { get; init; }
        public required bool clockCell { get; init; }
        public required bool acquired { get; init; }
        public required bool found { get; init; }
    }
}
