using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public static partial class MapleMachine
{

    public static (int X, int Y, bool Pressed) ReadAbsolutePointer(int port)
    {
        MapleInputState input = MapleConfiguration.InputState[port];
        return (input.AbsolutePosition.X, input.AbsolutePosition.Y, (input.MouseButtons & 4) == 0);
    }


    public static void SetAbsolutePointer(int port, int x, int y)
    {
        MapleInputState input = MapleConfiguration.InputState[port];
        input.AbsolutePosition.X = x;
        input.AbsolutePosition.Y = y;
    }



    public static (uint Keys, short X, short Y, ushort LeftTrigger, ushort RightTrigger) ReadControllerInput(int port)
    {
        MapleInputState input = MapleConfiguration.InputState[port];
        return (input.Keys,
            input.FullAxes[(int)PlainJoystickAxis.X1],
            input.FullAxes[(int)PlainJoystickAxis.Y1],
            input.HalfAxes[(int)PlainJoystickTrigger.L],
            input.HalfAxes[(int)PlainJoystickTrigger.R]);
    }


    public static (short X, short Y) ReadSecondaryStick(int port)
    {
        var axes = MapleConfiguration.InputState[port].FullAxes;
        return (axes[(int)PlainJoystickAxis.X2], axes[(int)PlainJoystickAxis.Y2]);
    }


    public static short ReadThirdHorizontalAxis(int port) =>
        MapleConfiguration.InputState[port].FullAxes[(int)PlainJoystickAxis.X3];


    public static void SetThirdHorizontalAxis(int port, short value) =>
        MapleConfiguration.InputState[port].FullAxes[(int)PlainJoystickAxis.X3] = value;


    public static void SetControllerInput(int port, uint keys, short x, short y, ushort leftTrigger, ushort rightTrigger,
        short secondaryX = 0, short secondaryY = 0)
    {
        MapleInputState input = MapleConfiguration.InputState[port];
        input.Keys = keys;
        input.FullAxes[(int)PlainJoystickAxis.X1] = x;
        input.FullAxes[(int)PlainJoystickAxis.Y1] = y;
        input.FullAxes[(int)PlainJoystickAxis.X2] = secondaryX;
        input.FullAxes[(int)PlainJoystickAxis.Y2] = secondaryY;
        input.HalfAxes[(int)PlainJoystickTrigger.L] = leftTrigger;
        input.HalfAxes[(int)PlainJoystickTrigger.R] = rightTrigger;
    }

    public static void SetMultiboardSlaves(int count) => MapleSettings.MultiboardSlaves = count;

}
