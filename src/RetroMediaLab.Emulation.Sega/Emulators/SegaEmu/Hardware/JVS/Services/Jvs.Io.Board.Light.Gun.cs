using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;

internal abstract unsafe partial class JvsIoBoard
{

    protected virtual void ReadLightGun(int player, uint buttons, out ushort x, out ushort y)
    {
        if ((buttons & NAOMI_RELOAD_KEY) != 0)
        {
            x = 0;
            y = 0;
        }
        else
        {
            var position = Parent.Machine.Configuration.InputState[player].AbsolutePosition;
            x = (ushort)position.X;
            y = (ushort)position.Y;
        }
    }

}
