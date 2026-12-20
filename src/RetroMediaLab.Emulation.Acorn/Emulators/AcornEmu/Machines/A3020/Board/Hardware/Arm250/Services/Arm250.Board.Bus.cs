using Arm250IoExtensionRegister = RetroMediaLab.Chips.CPU.ARM.ARM250.Contracts.Arm250IoExtensionRegister;
using Arm250BoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Hardware.Arm250.Constants.Arm250BoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Hardware.Arm250.Services;

internal sealed partial class Arm250Board
{
    internal static bool IsSuperIoAccess(uint address)=>
        (address&Arm250BoardConstants.GeneralMask)==Arm250BoardConstants.GeneralBase ||
        address>=Arm250BoardConstants.DackStart&&address<Arm250BoardConstants.DackEnd || address>=Arm250BoardConstants.TerminalStart&&address<Arm250BoardConstants.TerminalEnd;

    internal uint ReadIo(uint address)
    {
        if((address&Arm250BoardConstants.GeneralMask)==Arm250BoardConstants.GeneralBase)
        {
            Floppy.PrepareEvent();int port=(int)((address>>2)&0x3ff);
            return SuperIo.ReadWord(port);
        }
        if(IsSuperIoAccess(address))return ReadDma(address>=Arm250BoardConstants.TerminalStart);
        uint aligned=address&~3u;
        switch(aligned)
        {
            case Arm250BoardConstants.DeviceId:return _chip.ReadIoExtension(Arm250IoExtensionRegister.DeviceId);
            case Arm250BoardConstants.MonitorId:return _chip.ReadIoExtension(Arm250IoExtensionRegister.MonitorId);
            case Arm250BoardConstants.PrinterClear:return _chip.ReadIoExtension(Arm250IoExtensionRegister.PrinterClear);
            case Arm250BoardConstants.Joystick1:return _chip.ReadIoExtension(Arm250IoExtensionRegister.Joystick1, (byte)0xff);
            case Arm250BoardConstants.Joystick2:return _chip.ReadIoExtension(Arm250IoExtensionRegister.Joystick2, (byte)0xff);
        }
        if((address&0x00270000)!=0x00200000)return 0xffffffff;
        byte data=((RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Io)_chip).Read(address);
        return (address&0x7f)==0?(uint)(data|0x20):data;
    }
    internal void WriteIo(uint address,uint value)
    {
        if((address&Arm250BoardConstants.GeneralMask)==Arm250BoardConstants.GeneralBase)
        {
            Floppy.PrepareEvent();int port=(int)((address>>2)&0x3ff);
            SuperIo.WriteWord(port,(ushort)(value>>16));
            return;
        }
        if(IsSuperIoAccess(address)){WriteDma((byte)(value>>16),address>=Arm250BoardConstants.TerminalStart);return;}
        switch(address&~3u)
        {
            case Arm250BoardConstants.VideoLatch:_chip.WriteIoExtension(Arm250IoExtensionRegister.VideoControl,(byte)(value>>16));return;
            case Arm250BoardConstants.PrinterClear:_chip.WriteIoExtension(Arm250IoExtensionRegister.PrinterClear,(byte)(value>>16));return;
        }
        if((address&0x00270000)==0x00200000)((RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Io)_chip).Write(address,(byte)(value>>16));
    }
    private byte ReadDma(bool terminal)
    {
        Floppy.PrepareEvent();
        SuperIo.SetDmaBus(true,true,false,terminal);
        byte value=SuperIo.FloppyBusData??0xff;
        SuperIo.SetDmaBus(true,false,false,terminal);
        SuperIo.SetDmaBus(false,false,false,false);
        return value;
    }
    private void WriteDma(byte value,bool terminal)
    {
        Floppy.PrepareEvent();
        SuperIo.SetDmaBus(true,false,true,terminal,value);
        SuperIo.SetDmaBus(true,false,false,terminal,value);
        SuperIo.SetDmaBus(false,false,false,false);
    }
}
