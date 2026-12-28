using Command = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Command;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;
using Stage = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463RecordStage;
namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private sealed class ContextState
    {
        public required uint Signature { get; init; }
        public required int Version { get; init; }
        public required int Head { get; init; }
        public required int Sector { get; init; }
        public required bool TestMode { get; init; }
        public required bool Drq { get; init; }
        public required int[] Cylinders { get; init; }
        public required int[] Heads { get; init; }
        public required int[] Sectors { get; init; }
        public required int[] RecordLengths { get; init; }
        public required bool[] Specified { get; init; }
        public required int[] Latencies { get; init; }
        public required int[] WriteLatencies { get; init; }
        public required int[] Speeds { get; init; }
        public required int[] RotationsPerMinute { get; init; }
        public required int Unit { get; init; }
        public required bool Selected { get; init; }
        public required long[] Seeks { get; init; }
        public required long[] Reads { get; init; }
        public required long[] Writes { get; init; }
        public required int Activity { get; init; }
        public required int FormatDmaBytes { get; init; }
        public required int FormatRecordCount { get; init; }
        public required int Clock { get; init; }
        public required byte Status { get; init; }
        public required Command Command { get; init; }
        public required Phase Phase { get; init; }
        public required bool Initialized { get; init; }
        public required long[]? IdentifierTrackSectors { get; init; }
        public required int IdentifierIndex { get; init; }
        public required int IdentifierDmaBytes { get; init; }
        public required int IdentifierSectors { get; init; }
        public required bool Irq { get; init; }
        public required byte InterruptMode { get; init; }
        public required byte[] Parameters { get; init; }
        public required int ParameterRead { get; init; }
        public required int ParameterWrite { get; init; }
        public required bool Polling { get; init; }
        public required bool[] ReadyBuffers { get; init; }
        public required int RecordOffset { get; init; }
        public required int DiskBuffer { get; init; }
        public required int HostChunksRemaining { get; init; }
        public required bool RecordComplete { get; init; }
        public required bool RecordDmaDone { get; init; }
        public required bool BetweenRecords { get; init; }
        public required bool WriteReady { get; init; }
        public required bool WaitingForReadBuffer { get; init; }
        public required Stage RecordStage { get; init; }
        public required long[] RotationPositions { get; init; }
        public required long[] RotationRates { get; init; }
        public required long[]? RecordTrackSectors { get; init; }
        public required int PhysicalRecord { get; init; }
        public required int SearchTimeout { get; init; }
        public required long TimeoutClockPhase { get; init; }
        public required int[] SeekDelays { get; init; }
        public required byte ValidUnits { get; init; }
        public required byte CompletedSeeks { get; init; }
        public required int[] Tracks { get; init; }
        public required int Cylinder { get; init; }
        public required byte[] Specification { get; init; }
        public required int Delay { get; init; }
        public required int Remaining { get; init; }
        public required byte[] WriteSectorBuffer { get; init; }
        public required byte[][] Buffers { get; init; }
        public required int Buffer { get; init; }
        public required int BufferOffset { get; init; }
        public required uint LastEccSyndrome { get; init; }
        public required int LastEccLength { get; init; }
        public required bool LastEccAvailable { get; init; }
        public required byte ReadFieldStatus { get; init; }
        public required bool SelectedImagePresent { get; init; }
        public required bool[] SeekImagePresent { get; init; }
    }
}
