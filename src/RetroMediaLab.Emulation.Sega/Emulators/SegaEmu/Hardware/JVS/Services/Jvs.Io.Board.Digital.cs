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

    protected virtual void ReadDigitalIn(ReadOnlySpan<uint> buttons, Span<uint> values)
    {
        values[..4].Clear();
        for (int player = FirstPlayer; player < 4; player++)
        {
            for (int i = 0; i < _currentMapping.Length; i++)
                if (_currentMapping[i] == uint.MaxValue)
                {
                    if (_p2Mapping[i] == 0)
                        values[player - FirstPlayer] |= 1u << i;
                    else if (player == 0)
                        values[1] |= _p2Mapping[i];
                }
            uint keycode = buttons[player];
            if (keycode == 0)
                continue;
            if ((keycode & NAOMI_RELOAD_KEY) != 0)
                keycode |= NAOMI_BTN0_KEY;
            if (LightGunAsAnalog && (keycode & NAOMI_BTN0_KEY) != 0)
            {
                var input = MapleConfiguration.InputState[player].AbsolutePosition;
                if (input.X < 0 || input.X > 639 || input.Y < 0 || input.Y > 479 || (keycode & NAOMI_RELOAD_KEY) != 0)
                    keycode |= NAOMI_BTN1_KEY;
            }
            if (player == 1)
                for (int i = 0; i < _p1Mapping.Length; i++)
                    if ((keycode & (1u << i)) != 0)
                        values[0] |= _p1Mapping[i];
            for (int i = 0; i < _currentMapping.Length; i++)
                if ((keycode & (1u << i)) != 0 && _currentMapping[i] != uint.MaxValue)
                    values[player - FirstPlayer] |= _currentMapping[i];
            if (player == 0)
            {
                bool found = false;
                for (int i = 0; i < _p2Mapping.Length; i++)
                {
                    if ((keycode & (1u << i)) != 0)
                        values[1] |= _p2Mapping[i];
                    if (_p2Mapping[i] != 0)
                        found = true;
                }
                if (found)
                    break;
            }
        }
    }


    protected virtual void WriteDigitalOut(int count, ReadOnlySpan<byte> data)
    {
        uint newOutput = _digitalOutput;
        for (int i = 0; i < count && i < 4; i++)
        {
            uint mask = 0xffu << (i * 8);
            newOutput = (newOutput & ~mask) | ((uint)data[i] << (i * 8));
        }
        uint changes = newOutput ^ _digitalOutput;
        for (int i = 0; i < 32; i++)
            if ((changes & (1u << i)) != 0)
                MapleNetworkOutput.Output("lamp" + i, (int)((newOutput >> i) & 1));
        _digitalOutput = newOutput;
    }

}
