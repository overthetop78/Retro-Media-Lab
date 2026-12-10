using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Enums;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Common.Hardware.Arm250.Constants.Arm250BoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Common.Hardware.Arm250.Services;

internal sealed partial class Arm250Board
{
    private byte _parallelData;
    private byte _parallelControl;
    internal Func<byte>? ParallelInput {get;set;}
    internal Func<byte>? ParallelStatus {get;set;}
    internal Action<byte,byte>? ParallelOutputChanged {get;set;}
    internal byte Joystick1 {get;set;}=0xff;
    internal byte Joystick2 {get;set;}=0xff;
    private byte ReadPeripheral(UpcPeripheral peripheral,int register)=>peripheral switch
    {
        UpcPeripheral.Serial1=>Serial.Read(register),
        UpcPeripheral.Ide=>(byte)(Ide?.ReadCommand(register)??0xffff),
        UpcPeripheral.IdeControl=>Ide?.ReadControl(register)??0xff,
        UpcPeripheral.Parallel=>register switch
        {
            0=>(_parallelControl&0x20)!=0?ParallelInput?.Invoke()??0xff:_parallelData,
            1=>ParallelStatus?.Invoke()??0xff,
            2=>_parallelControl,
            _=>0xff
        },
        _=>0xff
    };
    private void WritePeripheral(UpcPeripheral peripheral,int register,byte value)
    {
        switch(peripheral)
        {
            case UpcPeripheral.Serial1:Serial.Write(register,value);break;
            case UpcPeripheral.Ide:Ide?.WriteCommand(register,value);break;
            case UpcPeripheral.IdeControl:Ide?.WriteControl(register,value);break;
            case UpcPeripheral.Parallel:
                if(register==0)_parallelData=value;
                else if(register==2)_parallelControl=(byte)(value&0x3f);
                if(register is 0 or 2)ParallelOutputChanged?.Invoke(_parallelData,_parallelControl);
                break;
        }
    }
}
