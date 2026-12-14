using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public sealed partial class MapleInputState
{
    internal struct AbsoluteCoordinates
    {
        internal int X;
        internal int Y;
    }


    internal struct RelativeCoordinates
    {
        internal short X;
        internal short Y;
        internal short Wheel;
    }


    internal uint Keys = uint.MaxValue;

    internal readonly ushort[] HalfAxes = new ushort[(int)PlainJoystickTrigger.Count];

    internal readonly short[] FullAxes = new short[(int)PlainJoystickAxis.Count];

    internal byte MouseButtons = byte.MaxValue;

    internal AbsoluteCoordinates AbsolutePosition = new() { X = -1, Y = -1 };

    internal RelativeCoordinates RelativePosition;

    internal MapleInputState() { }

}
