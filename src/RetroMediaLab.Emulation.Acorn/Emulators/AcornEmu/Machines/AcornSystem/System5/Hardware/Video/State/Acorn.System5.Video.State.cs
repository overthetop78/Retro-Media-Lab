using RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Contracts;
using RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using AcornSystem5VideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Video.Constants.AcornSystem5VideoConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Vdu80.Services;
using System.Runtime.InteropServices;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Video.Services;

internal sealed partial class AcornSystem5Video
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Contracts.Crtc6845State Crtc { get; init; }
        public required byte[] Ram { get; init; }
        public required int RamStart { get; init; }
        public required int CrtcStart { get; init; }
        public required byte[] Drawing { get; init; }
        public required byte[] Completed { get; init; }
        public required long CharacterClocks { get; init; }
        public required long FieldStartClock { get; init; }
        public required bool DrawingInterlaced { get; init; }
        public required int DrawingParity { get; init; }
        public required EmulationVideoScanMode ScanMode { get; init; }
        public required long CompletedFieldClocks { get; init; }
        public required byte[]? Monochrome { get; init; }
        public required int MonochromeRamIndex { get; init; }
        public required int MonochromeX { get; init; }
        public required int MonochromeY { get; init; }
        public required bool GroupSettledCharacters { get; init; }
        public required long RepresentedSettledCharacters { get; init; }
        public required bool GroupLinearCharacters { get; init; }
        public required long RepresentedLinearCharacters { get; init; }
    }
}
