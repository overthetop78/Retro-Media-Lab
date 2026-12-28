using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS374.Interfaces;
using Sn74Ls374ContextConstants = RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS374.Constants.Sn74Ls374ContextConstants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS374.Services;

public sealed partial class Sn74Ls374
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required long InputClockCount { get; init; }
        public required bool ClockHigh { get; init; }
        public required byte DataInput { get; init; }
        public required byte? StoredData { get; init; }
        public required bool OutputControlHigh { get; init; }
        public required byte? PublishedData { get; init; }
        public required bool PublishedDriven { get; init; }
        public required long ClockFrequency { get; init; }
    }
}
