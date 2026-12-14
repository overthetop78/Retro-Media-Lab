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

internal sealed class Jvs83713938CrackinDj(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : Jvs83713938(nodeId, parent, firstPlayer)
{
    private readonly short[] _motorRotation = new short[2];
    private readonly short[] _lastRel = new short[2];

    public override void Serialize(BinaryWriter writer)
    {
        base.Serialize(writer);
        foreach (short rotation in _motorRotation)
            writer.Write(rotation);
    }

    public override void Deserialize(BinaryReader reader, int version)
    {
        base.Deserialize(reader, version);
        if (version >= 841)
            for (int i = 0; i < _motorRotation.Length; i++)
                _motorRotation[i] = reader.ReadInt16();
    }

    protected override short ReadRotaryEncoders(int channel, short relX, short relY)
    {
        bool turntableOn = (Parent.IoBoards[1].DigitalOutput & 0x10) != 0;
        switch (channel)
        {
            case 0:
                if (turntableOn && relX == _lastRel[0]) _motorRotation[0] -= 10;
                _lastRel[0] = relX;
                return (short)(-relX + _motorRotation[0]);
            case 2:
                if (turntableOn && relY == _lastRel[1]) _motorRotation[1] -= 10;
                _lastRel[1] = relY;
                return (short)(relY + _motorRotation[1]);
            default:
                return 0;
        }
    }
}
