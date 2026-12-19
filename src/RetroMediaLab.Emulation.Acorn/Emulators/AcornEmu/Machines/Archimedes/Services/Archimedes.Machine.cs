using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.MEMC.Common.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Services;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Constants.ArchimedesBoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Services;

internal sealed class ArchimedesMachine : ArchimedesBoard
{
    internal ArchimedesMachine(ReadOnlyMemory<byte> rom, int ramBytes,
        Arm26Model processor = Arm26Model.Arm2, int cpuClockHz = C.DefaultCpuClockHz,
        int memoryClockHz = C.ReferenceClockHz, DateTime? initialTime = null, ReadOnlySpan<byte> initialCmosRam = default,
        bool st506 = false, MemcRevision memoryRevision = MemcRevision.Memc1A,
        int floppyDrives = C.FloppyDrives, bool serialPort = true)
        : base(rom, ramBytes, processor, cpuClockHz, memoryClockHz, initialTime, initialCmosRam, st506, memoryRevision, floppyDrives, serialPort)
    {
    }
}
