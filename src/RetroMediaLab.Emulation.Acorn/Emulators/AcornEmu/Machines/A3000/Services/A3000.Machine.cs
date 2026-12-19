using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.MEMC.Common.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Services;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Board.Constants.A3000BoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Services;

internal sealed class A3000Machine : A3000Board
{
    internal A3000Machine(ReadOnlyMemory<byte> rom, int ramBytes,
        Arm26Model processor = Arm26Model.Arm2, int cpuClockHz = C.DefaultCpuClockHz,
        int memoryClockHz = C.ReferenceClockHz, DateTime? initialTime = null, ReadOnlySpan<byte> initialCmosRam = default,
        bool st506 = false, MemcRevision memoryRevision = MemcRevision.Memc1A,
        int floppyDrives = C.FloppyDrives, bool serialPort = true)
        : base(rom, ramBytes, processor, cpuClockHz, memoryClockHz, initialTime, initialCmosRam, st506, memoryRevision, floppyDrives, serialPort)
    {
    }
}
