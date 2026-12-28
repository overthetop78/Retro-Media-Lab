using Master512RefreshContextConstants = RetroMediaLab.Chips.Custom.Acorn.Master512.Refresh.Constants.Master512RefreshContextConstants;
namespace RetroMediaLab.Chips.Custom.Acorn.Master512.Refresh.Services;

public sealed partial class Master512Refresh
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required bool RequestQ { get; init; }
        public required bool RefreshQ { get; init; }
        public required bool TimerOutput { get; init; }
        public required bool HoldAcknowledged { get; init; }
        public required bool UpperMemorySelected { get; init; }
    }
}
