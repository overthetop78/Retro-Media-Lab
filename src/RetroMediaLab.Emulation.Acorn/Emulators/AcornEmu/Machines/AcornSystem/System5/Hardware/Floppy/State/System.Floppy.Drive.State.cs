using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Floppy.Enums;
using Intel8271DriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Intel8271DriveConstants;
using System.IO;
using SystemFloppyDriveContextConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Floppy.Constants.SystemFloppyDriveContextConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Floppy.Services;

internal sealed partial class SystemFloppyDrive
{
    private sealed record MediaState(string? Path, string Format, bool ReadOnly, long Sectors, int SectorBytes, long Cylinders, int Heads);
    private sealed class DriveState
    {
        public required MediaState? Media { get; init; }
        public required uint[] Written { get; init; }
        public required int Heads { get; init; }
        public required int Track { get; init; }
        public required int Head { get; init; }
        public required uint Rotation { get; init; }
        public required long Time { get; init; }
        public required bool Selected { get; init; }
        public required bool Motor { get; init; }
        public required bool Writing { get; init; }
        public required uint[] Pulses { get; init; }
        public required int Pulse { get; init; }
        public required long WriteStart { get; init; }
        public required uint WritePhase { get; init; }
    }

    private sealed class ContextState
    {
        public required DriveState[] Drives { get; init; }
        public required int Version { get; init; }
        public required long Time { get; init; }
        public required long PulseEnd { get; init; }
        public required long Next { get; init; }
        public required byte Levels { get; init; }
        public required byte Known { get; init; }
        public required bool? Index { get; init; }
        public required bool? TrackZero { get; init; }
        public required bool? ProtectedDisk { get; init; }
    }
}
