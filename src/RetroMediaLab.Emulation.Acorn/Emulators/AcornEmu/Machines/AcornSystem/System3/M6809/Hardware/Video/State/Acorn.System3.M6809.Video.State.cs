using RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Contracts;
using RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Services;
using RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Services;
using AcornSystem3M6809VideoConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System3.M6809.Hardware.Video.Constants.AcornSystem3M6809VideoConstants;
using System.Runtime.InteropServices;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System3.M6809.Hardware.Video.Services;

internal sealed partial class AcornSystem3M6809Video
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required RetroMediaLab.Chips.Video.Motorola.M6845.Chip6845.Contracts.Crtc6845State Crtc { get; init; }
        public required byte[] Ram { get; init; }
        public required RetroMediaLab.Chips.Video.Philips.SAA50xx.SAA5050.Contracts.TeletextSaa5050State? Teletext { get; init; }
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
        public required int TeletextLineHalfDot { get; init; }
        public required int TeletextRasterParity { get; init; }
    }
}
