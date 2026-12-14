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

internal sealed class Jvs83713938Shootout(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : Jvs83713938(nodeId, parent, firstPlayer)
{
    private bool _button3Down;
    private readonly short[] _lastValue = new short[3];

    protected override void ReadDigitalIn(ReadOnlySpan<uint> buttons, Span<uint> values)
    {
        base.ReadDigitalIn(buttons, values);
        _button3Down = (values[0] & NAOMI_BTN3_KEY) != 0;
    }

    protected override short ReadRotaryEncoders(int channel, short relX, short relY)
    {
        switch (channel)
        {
            case 0: if (!_button3Down) _lastValue[0] = relX; break;
            case 1: if (!_button3Down) _lastValue[1] = relY; break;
            case 2: if (_button3Down) _lastValue[2] = relY; break;
            default: return 0;
        }
        return _lastValue[channel];
    }
}
