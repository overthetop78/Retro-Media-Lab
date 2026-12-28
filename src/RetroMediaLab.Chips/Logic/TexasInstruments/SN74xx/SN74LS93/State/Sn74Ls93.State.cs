using System.Numerics;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS93.Interfaces;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS93.Contracts;
using Sn74Ls93Constants = RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS93.Constants.Sn74Ls93Constants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS93.Services;

public sealed partial class Sn74Ls93
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required long[] Frequency { get; init; }
        public required long[] Counts { get; init; }
        public required long[] Due { get; init; }
        public required long[] Rise { get; init; }
        public required long[] Fall { get; init; }
        public required byte Clocks { get; init; }
        public required byte Resets { get; init; }
        public required byte Outputs { get; init; }
        public required byte Targets { get; init; }
        public required byte Pending { get; init; }
        public required byte Clearing { get; init; }
        public required byte Observed { get; init; }
        public required long Time { get; init; }
        public required long Next { get; init; }
        public required long PublishedNext { get; init; }
        public required bool Resolving { get; init; }
        public required Sn74Ls93Timing Timing { get; init; }
        public required long[] InputPeriod { get; init; }
        public required long[] InputHigh { get; init; }
        public required long[] InputFall { get; init; }
        public required long[] LastInputFall { get; init; }
        public required byte PeriodicInputs { get; init; }
        public required bool AdvancingPeriodic { get; init; }
        public required bool QaPatternActive { get; init; }
        public required long PublishedOutput { get; init; }
        public required bool GroupObservedIntervals { get; init; }
    }
}
