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

internal sealed unsafe partial class MapleRfidReaderWriterImpl
{

    public override void Serialize(BinaryWriter writer)
    {
        base.Serialize(writer);
        writer.Write(_cardData);
        writer.Write(_d4Seen);
        writer.Write(_cardInserted);
        writer.Write(_cardLocked);
    }


    public override void Deserialize(BinaryReader reader, int version)
    {
        base.Deserialize(reader, version);
        reader.BaseStream.ReadExactly(_cardData);
        _d4Seen = reader.ReadBoolean();
        _cardInserted = reader.ReadBoolean();
        _cardLocked = reader.ReadBoolean();
    }

}
