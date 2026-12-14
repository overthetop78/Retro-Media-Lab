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

internal sealed class Jvs83713844Samba(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : Jvs83713844(nodeId, parent, firstPlayer)
{
    protected override ushort ReadAnalogAxis(int player, int axis, bool inverted)
    {
        int result = Math.Min(base.ReadAnalogAxis(player, axis, inverted) & ~0xff, 0xf000);
        if (axis == 0)
            result = Math.Max(result - 0x2000, 0);
        else if (axis == 2)
            result = Math.Min(result + 0x2000, 0xf000);
        return (ushort)result;
    }
}
