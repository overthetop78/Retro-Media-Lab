using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Services;
using A3000BoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Constants.A3000BoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Services;

internal sealed class A3000Arm3Machine : A3000Arm3Board
{
    internal A3000Arm3Machine(ReadOnlyMemory<byte> rom, int ramBytes,
        int cpuClockHz = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Constants.A3000ModelConstants.Arm3ClockHz,
        int memoryClockHz = A3000BoardConstants.ReferenceClockHz, DateTime? initialTime = null, ReadOnlySpan<byte> initialCmosRam = default,
        bool st506 = false, MemcRevision memoryRevision = MemcRevision.Memc1A,
        int floppyDrives = A3000BoardConstants.FloppyDrives, bool serialPort = true)
        : base(rom, ramBytes, cpuClockHz, memoryClockHz, initialTime, initialCmosRam, st506, memoryRevision, floppyDrives, serialPort)
    {
    }
}
