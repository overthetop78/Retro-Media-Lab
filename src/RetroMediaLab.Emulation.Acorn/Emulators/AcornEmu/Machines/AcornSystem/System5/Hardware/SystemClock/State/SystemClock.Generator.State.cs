using System.Numerics;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemClock.Interfaces;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Services;
using SystemClockConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemClock.Constants.SystemClockConstants;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Contracts;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemClock.Services;

public sealed partial class SystemClockGenerator
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required bool Clock4PatternPublished { get; init; }
        public required byte[] Ic2 { get; init; }
        public required byte[] Ic3 { get; init; }
        public required byte[] Ic4 { get; init; }
        public required byte Levels { get; init; }
        public required byte PublishedLevels { get; init; }
        public required long InputClockCount { get; init; }
        public required bool OscillatorHigh { get; init; }
        public required byte ObservedClocks { get; init; }
        public required byte[] NextObserved { get; init; }
        public required long DeferredNetworkClocks { get; init; }
        public required bool DeferRepresentedResolution { get; init; }
        public required long StableClockOrigin { get; init; }
        public required bool Clock12CanGroup { get; init; }
        public required bool StableClock12Eligible { get; init; }
        public required bool StableDomainsAligned { get; init; }
        public required bool Ic4ClearHigh { get; init; }
        public required byte Ic2Pins { get; init; }
        public required long NextReceiverEdge { get; init; }
        public required bool Clock4CanChangeClock12Inputs { get; init; }
        public required long ReceiverPreAdvancedEnd { get; init; }
    }
}
