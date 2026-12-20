using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Contracts;
using Arm250BoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Hardware.Arm250.Constants.Arm250BoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Hardware.Arm250.Services;

internal sealed partial class Arm250Board
{
    internal Func<byte>? ParallelInput { get => SuperIo.ParallelInput; set => SuperIo.ParallelInput = value; }
    internal Func<byte>? ParallelStatus { get => SuperIo.ParallelStatus; set => SuperIo.ParallelStatus = value; }
    internal Action<byte,byte>? ParallelOutputChanged { get => SuperIo.ParallelOutputChanged; set => SuperIo.ParallelOutputChanged = value; }
    internal byte Joystick1 {get;set;}=0xff;
    internal byte Joystick2 {get;set;}=0xff;
    private byte ReadPeripheral(UpcPeripheral peripheral,int register)=>peripheral switch
    {
        UpcPeripheral.Ide=>(byte)(Ide?.ReadCommand(register)??0xffff),
        UpcPeripheral.IdeControl=>Ide?.ReadControl(register)??0xff,
        _=>0xff
    };
    private void WritePeripheral(UpcPeripheral peripheral,int register,byte value)
    {
        switch(peripheral)
        {
            case UpcPeripheral.Ide:Ide?.WriteCommand(register,value);break;
            case UpcPeripheral.IdeControl:Ide?.WriteControl(register,value);break;
        }
    }
}
