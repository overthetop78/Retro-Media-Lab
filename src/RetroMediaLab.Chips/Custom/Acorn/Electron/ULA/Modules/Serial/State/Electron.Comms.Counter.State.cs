using RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Enums;
namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

internal sealed partial class ElectronCommsCounter
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required string Component { get; init; }
        public required int InputPhase { get; init; }
        public required byte Divider { get; init; }
        public required int Value { get; init; }
        public required bool SoundLevel { get; init; }
        public required bool ReceiveClockEdge { get; init; }
    }
}
