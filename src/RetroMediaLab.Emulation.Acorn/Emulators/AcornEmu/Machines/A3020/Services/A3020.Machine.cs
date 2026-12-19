using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Services;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Hardware.Arm250.Constants.Arm250BoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Services;

internal sealed class A3020Machine : A3020Board
{
    internal A3020Machine(ReadOnlyMemory<byte> rom,int ramBytes,DateTime? initialTime=null,ReadOnlySpan<byte> initialCmosRam=default)
        :base(rom,ramBytes,Arm26Model.Arm250,C.CpuClockHz,C.CpuClockHz,initialTime,initialCmosRam,
            floppyDrives:1,serialPort:false)
    {
    }
}
