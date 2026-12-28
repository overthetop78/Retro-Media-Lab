using Cpu6809Constants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809Constants;
namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

public sealed partial class Cpu6809
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required bool ResetSequence { get; init; }
        public required byte A { get; init; }
        public required byte B { get; init; }
        public required byte DP { get; init; }
        public required byte CC { get; init; }
        public required ushort X { get; init; }
        public required ushort Y { get; init; }
        public required ushort U { get; init; }
        public required ushort S { get; init; }
        public required ushort PC { get; init; }
        public required long Cycles { get; init; }
        public required bool IrqInput { get; init; }
        public required bool FirqInput { get; init; }
        public required bool NmiInput { get; init; }
        public required bool IrqClocked { get; init; }
        public required bool FirqClocked { get; init; }
        public required bool IrqSampled { get; init; }
        public required bool FirqSampled { get; init; }
        public required bool NmiClocked { get; init; }
        public required int InterruptClockStages { get; init; }
        public required bool InterruptsInhibited { get; init; }
        public required bool NmiLevel { get; init; }
        public required bool NmiPending { get; init; }
        public required bool StackInitialized { get; init; }
        public required bool Sync { get; init; }
        public required bool Cwai { get; init; }
        public required bool FreeRun { get; init; }
        public required int IndexedCycles { get; init; }
        public required int PendingPage { get; init; }
        public required ushort WordResult { get; init; }
        public required byte ImmediateStoreFlags { get; init; }
        public required bool HaltInput { get; init; }
        public required bool HaltAcknowledged { get; init; }
        public required bool ResetInput { get; init; }
        public required bool ResetLatched { get; init; }
        public required long ResetStarted { get; init; }
        public required bool DmaInput { get; init; }
        public required bool DmaPending { get; init; }
        public required bool MemoryReady { get; init; }
        public required int DmaRefreshCounter { get; init; }
        public required int DmaInactiveCycles { get; init; }
        public required long ProcessorCycles { get; init; }
        public required int SourceClockPhase { get; init; }
        public required bool BusAvailable { get; init; }
        public required bool BusStatus { get; init; }
        public required bool NextBusAvailable { get; init; }
        public required bool NextBusStatus { get; init; }
        public required bool BusStatusPending { get; init; }
        public required bool BusDriversReleased { get; init; }
        public required bool ClockE { get; init; }
        public required bool ClockQ { get; init; }
        public required ushort? BusAddress { get; init; }
        public required bool? BusRead { get; init; }
        public required byte? BusOutputData { get; init; }
        public required ushort NextBusAddress { get; init; }
        public required bool NextBusRead { get; init; }
        public required byte? NextBusOutputData { get; init; }
        public required long InputClockCount { get; init; }
    }
}
