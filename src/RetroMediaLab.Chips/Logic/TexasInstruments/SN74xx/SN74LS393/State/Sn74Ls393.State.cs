using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS393.Interfaces;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS393.Contracts;
using System.Numerics;
using Sn74Ls393Constants = RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS393.Constants.Sn74Ls393Constants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS393.Services;

public sealed partial class Sn74Ls393
{
    private sealed class ChannelState
    {
        public required long Frequency { get; init; }
        public required long Clocks { get; init; }
        public required long QaRises { get; init; }
        public required long RequestedQaClock { get; init; }
        public required long Period { get; init; }
        public required long HighDuration { get; init; }
        public required long NextFall { get; init; }
        public required long LastFall { get; init; }
        public required bool ClockHigh { get; init; }
        public required bool ClearHigh { get; init; }
        public required bool QdPatternActive { get; init; }
        public required byte Outputs { get; init; }
        public required byte Observed { get; init; }
        public required byte EffectiveObserved { get; init; }
        public required long[] Due { get; init; }
        public required byte Clearing { get; init; }
        public required byte Pending { get; init; }
    }

    private sealed class ContextState
    {
        public required ChannelState[] Channels { get; init; }
        public required int Version { get; init; }
        public required long PublishedOutputDeadline { get; init; }
        public required long[] ToggleDelays { get; init; }
        public required long MaximumRippleNanoseconds { get; init; }
        public required long ClearNanoseconds { get; init; }
        public required long UpperRippleNanoseconds { get; init; }
        public required bool Resolving { get; init; }
        public required long NextEvent { get; init; }
        public required long PublishedDeadline { get; init; }
        public required Sn74Ls393Timing Timing { get; init; }
        public required long TimeNanoseconds { get; init; }
        public required byte PeriodicChannels { get; init; }
        public required bool AdvancingPeriodic { get; init; }
        public required bool UpdatingQdPatterns { get; init; }
        public required byte QdPendingPatterns { get; init; }
    }
}
