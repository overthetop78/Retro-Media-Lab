using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;

internal abstract unsafe partial class JvsIoBoard
{

    public virtual void Serialize(BinaryWriter writer)
    {
        writer.Write(_nodeId);
        writer.Write(LightGunAsAnalog);
        foreach (int count in _coinCount)
            writer.Write(count);
    }


    public virtual void Deserialize(BinaryReader reader, int version)
    {
        _nodeId = reader.ReadByte();
        LightGunAsAnalog = reader.ReadBoolean();
        if (version >= 841)
            for (int i = 0; i < _coinCount.Length; i++)
                _coinCount[i] = reader.ReadInt32();
        else
            Array.Clear(_coinCount);
    }

}
