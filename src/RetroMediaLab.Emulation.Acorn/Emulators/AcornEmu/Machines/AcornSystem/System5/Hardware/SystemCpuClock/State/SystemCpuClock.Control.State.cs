using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemCpuClock.Interfaces;
using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74LS74A.Services;
using SystemCpuClockConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemCpuClock.Constants.SystemCpuClockConstants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornSystem.System5.Hardware.SystemCpuClock.Services;

public sealed partial class SystemCpuClockControl
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required byte[] Ic5 { get; init; }
        public required bool WaitHigh { get; init; }
        public required bool BusRequestHigh { get; init; }
        public required bool CpuRead { get; init; }
        public required bool MemoryReady { get; init; }
        public required long ClockFrequency { get; init; }
        public required bool SelectedClockHigh { get; init; }
        public required bool CpuClockHigh { get; init; }
        public required bool Ready { get; init; }
    }
}
