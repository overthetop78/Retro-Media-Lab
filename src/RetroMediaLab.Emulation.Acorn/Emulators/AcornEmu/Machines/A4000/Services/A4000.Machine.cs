using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Services;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Hardware.Arm250.Constants.Arm250BoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Services;

internal sealed class A4000Machine : A4000Board
{
    internal A4000Machine(ReadOnlyMemory<byte> rom,int ramBytes,DateTime? initialTime=null,ReadOnlySpan<byte> initialCmosRam=default)
        :base(rom,ramBytes,Arm26Model.Arm250,C.CpuClockHz,C.CpuClockHz,initialTime,initialCmosRam,
            floppyDrives:1,serialPort:false)
    {
    }
}
