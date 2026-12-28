using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS74A.Interfaces;
using Sn74Ls74Constants = RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS74A.Constants.Sn74Ls74Constants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS74A.Services;

public sealed partial class Sn74Ls74
{
    private sealed class ChannelState
    {
        public required long Frequency { get; init; }
        public required long Clocks { get; init; }
        public required bool ClockHigh { get; init; }
        public required bool Data { get; init; }
        public required bool PresetHigh { get; init; }
        public required bool ClearHigh { get; init; }
        public required byte Outputs { get; init; }
    }

    private sealed class ContextState
    {
        public required ChannelState[] Channels { get; init; }
        public required int Version { get; init; }

    }
}
