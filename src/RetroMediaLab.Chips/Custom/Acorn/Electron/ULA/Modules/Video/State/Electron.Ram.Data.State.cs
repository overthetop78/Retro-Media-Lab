using RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Enums;
namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

internal sealed partial class ElectronRamData
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required string Component { get; init; }
        public required byte PinGroups { get; init; }
    }
}
