using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Services;
using ArchimedesBoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Constants.ArchimedesBoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Services;

internal sealed class ArchimedesArm3Machine : ArchimedesArm3Board
{
    internal ArchimedesArm3Machine(ReadOnlyMemory<byte> rom, int ramBytes,
        int cpuClockHz = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Constants.ArchimedesModelConstants.Arm3ClockHz,
        int memoryClockHz = ArchimedesBoardConstants.ReferenceClockHz, DateTime? initialTime = null, ReadOnlySpan<byte> initialCmosRam = default,
        bool st506 = false, MemcRevision memoryRevision = MemcRevision.Memc1A,
        int floppyDrives = ArchimedesBoardConstants.FloppyDrives, bool serialPort = true)
        : base(rom, ramBytes, cpuClockHz, memoryClockHz, initialTime, initialCmosRam, st506, memoryRevision, floppyDrives, serialPort)
    {
    }
}
