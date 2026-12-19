using R = RetroMediaLab.Chips.CPU.ARM.ARM250.Enums.Arm250IoExtensionRegister;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Hardware.Arm250.Constants.Arm250BoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A4000.Board.Hardware.Arm250.Services;

internal sealed partial class Arm250Board
{
    internal static bool IsSuperIoAccess(uint address)=>
        (address&C.GeneralMask)==C.GeneralBase ||
        address>=C.DackStart&&address<C.DackEnd || address>=C.TerminalStart&&address<C.TerminalEnd;

    internal uint ReadIo(uint address)
    {
        if((address&C.GeneralMask)==C.GeneralBase)
        {
            Floppy.PrepareEvent();int port=(int)((address>>2)&0x3ff);
            if(port==0x1f0 && SuperIo.Configuration.TryDecode(port,out var peripheral,out _) &&
                peripheral==RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Enums.UpcPeripheral.Ide)
                return Ide?.ReadCommand(0)??0xffff;
            return SuperIo.Read(port);
        }
        if(IsSuperIoAccess(address))return ReadDma(address>=C.TerminalStart);
        uint aligned=address&~3u;
        switch(aligned)
        {
            case C.DeviceId:return _chip.ReadIoExtension(R.DeviceId);
            case C.MonitorId:return _chip.ReadIoExtension(R.MonitorId);
            case C.PrinterClear:return _chip.ReadIoExtension(R.PrinterClear);
            case C.Joystick1:return _chip.ReadIoExtension(R.Joystick1, (byte)0xff);
            case C.Joystick2:return _chip.ReadIoExtension(R.Joystick2, (byte)0xff);
        }
        if((address&0x00270000)!=0x00200000)return 0xffffffff;
        byte data=((RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Io)_chip).Read(address);
        return (address&0x7f)==0?(uint)(data|0x20):data;
    }
    internal void WriteIo(uint address,uint value)
    {
        if((address&C.GeneralMask)==C.GeneralBase)
        {
            Floppy.PrepareEvent();int port=(int)((address>>2)&0x3ff);
            if(port==0x1f0 && SuperIo.Configuration.TryDecode(port,out var peripheral,out _) &&
                peripheral==RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Enums.UpcPeripheral.Ide)
                Ide?.WriteCommand(0,(ushort)(value>>16));
            else SuperIo.Write(port,(byte)(value>>16));
            return;
        }
        if(IsSuperIoAccess(address)){WriteDma((byte)(value>>16),address>=C.TerminalStart);return;}
        switch(address&~3u)
        {
            case C.VideoLatch:_chip.WriteIoExtension(R.VideoControl,(byte)(value>>16));return;
            case C.PrinterClear:_chip.WriteIoExtension(R.PrinterClear,(byte)(value>>16));return;
        }
        if((address&0x00270000)==0x00200000)((RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Io)_chip).Write(address,(byte)(value>>16));
    }
    private byte ReadDma(bool terminal)
    {
        Floppy.PrepareEvent();
        SuperIo.SetDmaBus(true,true,false,terminal);
        byte value=SuperIo.Floppy.BusData??0xff;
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
