using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services;

using RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;
using RetroMediaLab.Emulation.Interfaces;
using Chip = RetroMediaLab.Chips.CPU.ARM.ARM250.Services.Arm250;
using Arm250BoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Hardware.Arm250.Constants.Arm250BoardConstants;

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

        SuperIo.SerialInterruptChanged=active=>((RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Io)chip).SetIrqB(Arm250BoardConstants.SerialInterrupt,active);
        {
            Ide=new AtaPio(unit=>hardDisks(unit),Arm250BoardConstants.ReferenceClockHz,unit=>hardDisks(unit)?.Mechanics);
            Ide.InterruptChanged=active=>((RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Io)chip).SetIrqB(Arm250BoardConstants.IdeInterrupt,active);
        }
        SuperIo.ReadPeripheral=ReadPeripheral;
        SuperIo.ReadIdeData=()=>Ide?.ReadCommand(0)??0xffff;
        SuperIo.WriteIdeData=value=>Ide?.WriteCommand(0,value);
        SuperIo.WritePeripheral=WritePeripheral;
        SuperIo.FloppyInterruptChanged=active=>((RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Io)chip).SetIrqB(Arm250BoardConstants.FloppyInterrupt,active);
        SuperIo.FloppyDataRequestChanged=active=>((RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Io)chip).SetFiq(Arm250BoardConstants.FloppyRequest,active);
    }
    internal Upc82C711 SuperIo {get;}
    internal Arm250FloppyDrive Floppy {get;}=null!;

    internal AtaPio? Ide {get;}
    internal int HardDiskDriveCount=>Ide is null?0:1;
    internal void Advance(int ticks)
    {
        Floppy.Advance(ticks);
        SuperIo.AdvanceSerial(ticks);
        Ide?.Advance(ticks);
    }
    internal void Reset(bool cold)
    {
        Floppy.BeforeReset();
        if(cold)SuperIo.PowerOn();else SuperIo.Reset();
        SuperIo.ResetSerial();Ide?.Reset();
        SuperIo.ResetParallel();
        ((RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Io)_chip).SetIrqA(Arm250BoardConstants.PrinterInterrupt,false);
    }
}
