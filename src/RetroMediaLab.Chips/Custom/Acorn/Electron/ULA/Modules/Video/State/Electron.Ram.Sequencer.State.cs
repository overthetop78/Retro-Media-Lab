using RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Enums;
namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

internal sealed partial class ElectronRamSequencer
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required string Component { get; init; }
        public required byte[] Data { get; init; }
        public required ushort Address { get; init; }
        public required byte Row { get; init; }
        public required byte WriteData { get; init; }
        public required bool Write { get; init; }
        public required bool Refresh { get; init; }
        public required int Phase { get; init; }
        public required ElectronRamEvent Event { get; init; }
        public required bool Busy { get; init; }
    }
}
