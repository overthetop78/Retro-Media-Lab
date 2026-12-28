using RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Enums;
namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

internal sealed partial class ElectronVideo
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required string Component { get; init; }
        public required bool CpuClockHeld { get; init; }
        public required bool CpuClockDirty { get; init; }
        public required byte[] Ram { get; init; }
        public required byte[] Timing { get; init; }
        public required byte[] Registers { get; init; }
        public required int[] PackedPalette { get; init; }
        public required byte[] Drawing { get; init; }
        public required byte[] Completed { get; init; }
        public required int Line { get; init; }
        public required int Raster { get; init; }
        public required int Start { get; init; }
        public required int RowAddress { get; init; }
        public required int ByteAddress { get; init; }
        public required byte Data { get; init; }
        public required int ModeHeight { get; init; }
        public required int ModeRasters { get; init; }
        public required int BytePoints { get; init; }
        public required int PixelShift { get; init; }
        public required int PenMask { get; init; }
        public required int PixelColor { get; init; }
        public required byte NextVideoData { get; init; }
        public required ushort CpuRamAddress { get; init; }
        public required byte CpuRamWriteData { get; init; }
        public required bool CpuRamWrite { get; init; }
        public required bool CpuEligible { get; init; }
        public required bool CpuPriority { get; init; }
        public required bool CpuTransfer { get; init; }
        public required bool VideoTransfer { get; init; }
        public required bool CpuClockHigh { get; init; }
        public required int Mode { get; init; }
        public required long Frame { get; init; }
        public required bool ClockInterruptEdge { get; init; }
        public required bool DisplayEndInterruptEdge { get; init; }
        public required int VideoAddress { get; init; }
        public required bool CpuRamPending { get; init; }
        public required byte CpuRamData { get; init; }
    }
}
