using System.Numerics;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS00.Interfaces;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS00.Contracts;
using Sn74Ls00Constants = RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS00.Constants.Sn74Ls00Constants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS00.Services;

public sealed partial class Sn74Ls00
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required long[] Due { get; init; }
        public required long Rise { get; init; }
        public required long Fall { get; init; }
        public required long Unknown { get; init; }
        public required byte A { get; init; }
        public required byte B { get; init; }
        public required byte Outputs { get; init; }
        public required byte Targets { get; init; }
        public required long Time { get; init; }
        public required long Next { get; init; }
        public required long PublishedNext { get; init; }
        public required byte Pending { get; init; }
        public required byte Observed { get; init; }
        public required bool Resolving { get; init; }
        public required Sn74Ls00Timing Timing { get; init; }
    }
}
