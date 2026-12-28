using RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4013B.Interfaces;
using RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4013B.Contracts;
using Cd4013BConstants = RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4013B.Constants.Cd4013BConstants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.CD4000.CD4013B.Services;

public sealed partial class Cd4013B
{
    private sealed class ChannelState
    {
        public required long Frequency { get; init; }
        public required long Clocks { get; init; }
        public required byte Data { get; init; }
        public required bool ClockHigh { get; init; }
        public required bool SetHigh { get; init; }
        public required bool ResetHigh { get; init; }
        public required byte Logical { get; init; }
        public required byte Outputs { get; init; }
        public required long QDue { get; init; }
        public required long NotQDue { get; init; }
    }

    private sealed class ContextState
    {
        public required ChannelState[] Channels { get; init; }
        public required int Version { get; init; }
        public required long ClockDelay { get; init; }
        public required long RiseDelay { get; init; }
        public required long FallDelay { get; init; }
        public required long Time { get; init; }
        public required long Next { get; init; }
        public required long PublishedNext { get; init; }
        public required bool Resolving { get; init; }
        public required Cd4013BTiming Timing { get; init; }
    }
}
