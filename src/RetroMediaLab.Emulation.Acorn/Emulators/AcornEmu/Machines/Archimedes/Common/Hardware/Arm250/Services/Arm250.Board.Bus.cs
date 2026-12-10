using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Common.Hardware.Arm250.Enums;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Common.Hardware.Arm250.Constants.Arm250BoardConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Common.Hardware.Arm250.Services;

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
            case C.DeviceId:return 5;
            case C.MonitorId:return 0x0f;
            case C.PrinterClear:_chip.Ioc.SetIrqA(C.PrinterInterrupt,false);return 0;
            case C.Joystick1:return _model==Arm250BoardModel.A3010?Joystick1:0xffu;
            case C.Joystick2:return _model==Arm250BoardModel.A3010?Joystick2:0xffu;
        }
        if((address&0x00270000)!=0x00200000)return 0xffffffff;
        byte data=_chip.Ioc.Read(address);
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
            case C.VideoLatch:_chip.WriteVideoControl((byte)(value>>16));return;
            case C.PrinterClear:_chip.Ioc.SetIrqA(C.PrinterInterrupt,false);return;
        }
        if((address&0x00270000)==0x00200000)_chip.Ioc.Write(address,(byte)(value>>16));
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
