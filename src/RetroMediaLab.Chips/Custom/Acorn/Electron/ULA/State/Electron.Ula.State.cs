using RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Enums;
namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

public sealed partial class ElectronUla
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required string Component { get; init; }
        public required bool Nmi { get; init; }
        public required bool RamPriority { get; init; }
        public required bool CpuSlowAccess { get; init; }
        public required bool CpuRamAccess { get; init; }
        public required int CpuPhase { get; init; }
        public required int CpuDelay { get; init; }
        public required bool CpuFirstPeriod { get; init; }
        public required byte[] Video { get; init; }
        public required byte Status { get; init; }
        public required byte Interrupts { get; init; }
        public required int Comms { get; init; }
        public required byte[] CommsCounter { get; init; }
        public required byte Received { get; init; }
        public required int TransmitBits { get; init; }
        public required bool TransmitSynchronized { get; init; }
        public required int TransmitFrame { get; init; }
        public required bool OutputLevel { get; init; }
        public required bool LastInputLevel { get; init; }
        public required bool HaveInputEdge { get; init; }
        public required int ReceiveStep { get; init; }
        public required int ReceivePhase { get; init; }
        public required int CarrierPhase { get; init; }
        public required int CarrierBits { get; init; }
        public required bool CarrierReported { get; init; }
        public required bool ReceiveMark { get; init; }
        public required int RomPage { get; init; }
        public required bool Motor { get; init; }
        public required bool CapsLock { get; init; }
    }
}
