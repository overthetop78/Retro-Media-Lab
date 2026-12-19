using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services;
using RetroMediaLab.Chips.IO.NationalSemiconductor.UART.NS16450.Services;
using RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;
using RetroMediaLab.Emulation.Interfaces;
using Chip = RetroMediaLab.Chips.CPU.ARM.ARM250.Services.Arm250;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Hardware.Arm250.Constants.Arm250BoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Hardware.Arm250.Services;

internal sealed partial class Arm250Board
{
    private readonly Chip _chip;
    private readonly Func<int,IEmulationDiskImage?> _hardDiskImages;
    internal Arm250Board(Chip chip,Func<int,IEmulationDiskImage?> floppies,Func<int,IEmulationDiskImage?> hardDisks)
    {
        _chip=chip;_hardDiskImages=hardDisks;
        Floppy=new Arm250FloppyDrive(floppies,((RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Io)chip));
        SuperIo=new Upc82C711(Floppy.Status,Floppy.Step, driveTypeHigh: true, alternatePrecompensation: false);
        Floppy.Connect(SuperIo);
        Serial=new Ns16450(C.ReferenceClockHz,C.ReferenceClockHz,13);
        Serial.InterruptChanged=active=>((RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Io)chip).SetIrqB(C.SerialInterrupt,active);
        {
            Ide=new AtaPio(unit=>hardDisks(unit),C.ReferenceClockHz,unit=>hardDisks(unit)?.Mechanics);
            Ide.InterruptChanged=active=>((RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Io)chip).SetIrqB(C.IdeInterrupt,active);
        }
        SuperIo.ReadPeripheral=ReadPeripheral;
        SuperIo.WritePeripheral=WritePeripheral;
        SuperIo.FloppyInterruptChanged=active=>((RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Io)chip).SetIrqB(C.FloppyInterrupt,active);
        SuperIo.FloppyDataRequestChanged=active=>((RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Io)chip).SetFiq(C.FloppyRequest,active);
    }
    internal Upc82C711 SuperIo {get;}
    internal Arm250FloppyDrive Floppy {get;}=null!;
    internal Ns16450 Serial {get;}
    internal AtaPio? Ide {get;}
    internal int HardDiskDriveCount=>Ide is null?0:1;
    internal void Advance(int ticks)
    {
        Floppy.Advance(ticks);
        Serial.Advance(ticks);
        Ide?.Advance(ticks);
    }
    internal void Reset(bool cold)
    {
        Floppy.BeforeReset();
        if(cold)SuperIo.PowerOn();else SuperIo.Reset();
        Serial.Reset();Ide?.Reset();
        _parallelData=0;_parallelControl=0;
        ((RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Io)_chip).SetIrqA(C.PrinterInterrupt,false);
    }
}
