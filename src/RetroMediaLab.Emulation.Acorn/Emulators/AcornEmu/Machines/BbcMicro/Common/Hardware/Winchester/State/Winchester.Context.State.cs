using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using WinchesterDriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Constants.WinchesterDriveConstants;
using ScsiHostAdapterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Constants.ScsiHostAdapterConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Services;

internal sealed partial class Winchester
{
    private sealed record MediaState(string? Path, string Format, bool ReadOnly, long Sectors, int SectorBytes, long Cylinders, int Heads);
    private sealed class ContextState
    {
        public required bool Enabled { get; init; }
        public required MediaState?[] Media { get; init; }
        public required byte[]? Controller { get; init; }
        public required byte[]?[] Storage { get; init; }
        public required int Version { get; init; }
        public required long? NextClockEvent { get; init; }
    }
}
