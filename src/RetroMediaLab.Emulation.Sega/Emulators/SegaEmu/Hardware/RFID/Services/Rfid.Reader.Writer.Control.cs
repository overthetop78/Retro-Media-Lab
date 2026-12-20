using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;

internal abstract partial class MapleRfidReaderWriter
{
    internal static MapleDevice Create() => new MapleRfidReaderWriterImpl();

}

internal sealed unsafe partial class MapleRfidReaderWriterImpl
{

    private uint GetStatus()
    {
        uint status = 1;
        if (_cardInserted)
            status &= ~1u;
        if (_cardLocked)
            status |= 0x40;
        return status;
    }


    protected internal override void OnSetup()
    {
        Array.Clear(_cardData);
        _transientData = false;
    }

}
