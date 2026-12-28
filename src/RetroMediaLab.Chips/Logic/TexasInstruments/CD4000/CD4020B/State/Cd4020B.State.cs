using System.Numerics;
using RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4020B.Interfaces;
using RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4020B.Contracts;
using Cd4020BConstants = RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4020B.Constants.Cd4020BConstants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4020B.Services;

public sealed partial class Cd4020B
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required long[] Due { get; init; }
        public required long FirstStageDelay { get; init; }
        public required long StageDelay { get; init; }
        public required long ResetDelay { get; init; }
        public required long FullRipple { get; init; }
        public required long Time { get; init; }
        public required long Clocks { get; init; }
        public required bool ClockHigh { get; init; }
        public required bool ResetHigh { get; init; }
        public required ushort Levels { get; init; }
        public required ushort Targets { get; init; }
        public required ushort Resetting { get; init; }
        public required ushort Pending { get; init; }
        public required ushort Observed { get; init; }
        public required ushort EffectiveObserved { get; init; }
        public required long Next { get; init; }
        public required long PublishedNext { get; init; }
        public required bool Resolving { get; init; }
        public required Cd4020BTiming Timing { get; init; }
        public required long ClockFrequency { get; init; }
    }
}
