using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;

internal abstract partial class MapleRfidReaderWriter : MapleBaseMie { }

internal sealed unsafe partial class MapleRfidReaderWriterImpl : MapleRfidReaderWriter
{

    private readonly byte[] _cardData = new byte[128];

    private bool _d4Seen;

    private bool _cardInserted;

    private bool _cardLocked;

    private bool _transientData;


    public override MapleDeviceType DeviceType => MapleDeviceType.RfidReaderWriter;

}
