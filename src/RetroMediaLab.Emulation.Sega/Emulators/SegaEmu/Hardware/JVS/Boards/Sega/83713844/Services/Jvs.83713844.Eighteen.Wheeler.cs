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

internal sealed class Jvs83713844EighteenWheeler(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : Jvs83713844Racing(nodeId, parent, firstPlayer)
{
    private sbyte _gear;
    private bool _transitionWait;

    public override void Serialize(BinaryWriter writer)
    {
        writer.Write(_gear);
        base.Serialize(writer);
    }

    public override void Deserialize(BinaryReader reader, int version)
    {
        if (version >= 826)
            _gear = reader.ReadSByte();
        base.Deserialize(reader, version);
    }

    protected override void ReadDigitalIn(ReadOnlySpan<uint> buttons, Span<uint> values)
    {
        base.ReadDigitalIn(buttons, values);
        if ((buttons[0] & NAOMI_BTN2_KEY) != 0)
        {
            _gear = -1;
        }
        else if ((buttons[0] & NAOMI_BTN1_KEY) != 0)
        {
            if (!_transitionWait)
            {
                _gear = _gear == 0 ? (sbyte)1 : (sbyte)0;
                _transitionWait = true;
            }
        }
        else
        {
            _transitionWait = false;
        }
        switch (_gear)
        {
            case -1:
                values[1] |= NAOMI_LEFT_KEY | NAOMI_DOWN_KEY;
                values[1] &= ~NAOMI_UP_KEY;
                break;
            default:
                values[1] |= NAOMI_DOWN_KEY;
                values[1] &= ~(NAOMI_UP_KEY | NAOMI_LEFT_KEY);
                break;
            case 1:
                values[1] &= ~(NAOMI_LEFT_KEY | NAOMI_DOWN_KEY);
                values[1] |= NAOMI_UP_KEY;
                break;
        }
    }

    protected override ushort ReadAnalogAxis(int player, int axis, bool inverted)
    {
        ushort result = base.ReadAnalogAxis(player, axis, inverted);
        return axis == 0 ? Math.Min((ushort)0xefff, Math.Max((ushort)0x1000, result)) : result;
    }
}
