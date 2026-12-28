using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Interfaces;
using Sn74S163Constants = RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Constants.Sn74S163Constants;
namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Services;

public sealed partial class Sn74S163
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required bool ClearHigh { get; init; }
        public required bool LoadHigh { get; init; }
        public required bool EnableP { get; init; }
        public required byte EnableTMask { get; init; }
        public required byte Data { get; init; }
        public required byte PublishedOutputs { get; init; }
        public required bool ClockPending { get; init; }
        public required byte CapturedCount { get; init; }
        public required long InputClockCount { get; init; }
        public required bool ClockHigh { get; init; }
        public required byte Count { get; init; }
        public required long ClockFrequency { get; init; }
    }
}
