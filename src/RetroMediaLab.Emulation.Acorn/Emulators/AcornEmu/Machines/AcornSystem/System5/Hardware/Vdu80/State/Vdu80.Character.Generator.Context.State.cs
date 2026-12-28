using Vdu80CharacterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Vdu80.Constants.Vdu80CharacterConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Vdu80.Interfaces;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS165.Services;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS374.Services;
using RetroMediaLab.Chips.Memory.NationalSemiconductor.MM52116.Services;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.Vdu80.Services;

public sealed partial class Vdu80CharacterGenerator
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required bool RepresentingCharacter { get; init; }
        public required long TimeNanoseconds { get; init; }
        public required long Fraction { get; init; }
        public required long? RomDeadline { get; init; }
        public required long? LoadDeadline { get; init; }
        public required long? DisplayDeadline { get; init; }
        public required long? CursorDeadline { get; init; }
        public required long NextDeadline { get; init; }
        public required bool DotClockHigh { get; init; }
        public required bool CharacterClockHigh { get; init; }
        public required byte[] Latch { get; init; }
        public required byte[] Serializer { get; init; }
        public required byte[] Rom { get; init; }
        public required byte[] CursorCircuit { get; init; }
        public required byte CharacterData { get; init; }
        public required byte RasterAddress { get; init; }
        public required byte? LatchedData { get; init; }
        public required bool DisplayInput { get; init; }
        public required bool DelayedDisplay { get; init; }
        public required bool DisplayKnown { get; init; }
        public required bool DisplayHigh { get; init; }
        public required bool SerialKnown { get; init; }
        public required bool SerialHigh { get; init; }
        public required bool? VideoWhite { get; init; }
        public required bool Cursor { get; init; }
        public required bool Inverted { get; init; }
        public required bool StableClockCandidate { get; init; }
    }
}
