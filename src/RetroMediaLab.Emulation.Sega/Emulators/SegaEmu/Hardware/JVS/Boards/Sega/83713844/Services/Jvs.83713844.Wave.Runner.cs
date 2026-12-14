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

internal sealed class Jvs83713844WaveRunner(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : Jvs83713844MotorBoard(nodeId, parent, firstPlayer)
{
    protected override byte Process(byte input)
    {
        int output = (byte)~Output;
        if (input == 0xff)
            output = 0;
        else if ((input & 0xf) == 0xf)
        {
            input >>= 4;
            output = 1 << (input > 7 ? 14 - input : input);
        }
        else if ((input & 0xf0) == 0xf0)
        {
            input &= 0xf;
            output = 1 << (input > 7 ? input - 7 : 7 - input);
        }
        return (byte)~output;
    }
}
