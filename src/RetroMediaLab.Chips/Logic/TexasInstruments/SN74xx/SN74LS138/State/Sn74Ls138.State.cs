using System.Numerics;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS138.Enums;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS138.Interfaces;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS138.Contracts;
using Sn74Ls138Constants = RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS138.Constants.Sn74Ls138Constants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS138.Services;

public sealed partial class Sn74Ls138
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required long[] Due { get; init; }
        public required byte Inputs { get; init; }
        public required byte InputKnown { get; init; }
        public required byte Levels { get; init; }
        public required byte Known { get; init; }
        public required byte Targets { get; init; }
        public required byte TargetKnown { get; init; }
        public required byte Pending { get; init; }
        public required byte Observed { get; init; }
        public required long Time { get; init; }
        public required long Next { get; init; }
        public required long PublishedNext { get; init; }
        public required bool Resolving { get; init; }
        public required Sn74Ls138Timing Timing { get; init; }
        public required long PublishedOutputNext { get; init; }
    }
}
