using RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Enums;
namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

internal sealed partial class ElectronVideoTiming
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required string Component { get; init; }
        public required int Line { get; init; }
        public required int Dot { get; init; }
        public required int PictureClock { get; init; }
        public required long Fields { get; init; }
        public required bool FieldEnded { get; init; }
        public required bool RtcEdge { get; init; }
        public required bool DisplayEndEdge { get; init; }
    }
}
