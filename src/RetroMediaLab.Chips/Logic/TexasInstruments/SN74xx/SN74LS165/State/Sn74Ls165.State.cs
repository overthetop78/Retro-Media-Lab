using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS165.Interfaces;
using Sn74Ls165Constants = RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS165.Constants.Sn74Ls165Constants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS165.Services;

public sealed partial class Sn74Ls165
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required long InputClockCount { get; init; }
        public required long ShiftClockCount { get; init; }
        public required bool ClockHigh { get; init; }
        public required bool ClockInhibitHigh { get; init; }
        public required bool ShiftLoadHigh { get; init; }
        public required bool GatedClockHigh { get; init; }
        public required bool ClockPending { get; init; }
        public required byte ParallelData { get; init; }
        public required byte ParallelKnownBits { get; init; }
        public required bool? SerialInput { get; init; }
        public required byte Register { get; init; }
        public required byte KnownBits { get; init; }
        public required byte PublishedOutput { get; init; }
        public required long ClockFrequency { get; init; }
        public required int StableShifts { get; init; }
        public required bool StableDeadlineValid { get; init; }
    }
}
