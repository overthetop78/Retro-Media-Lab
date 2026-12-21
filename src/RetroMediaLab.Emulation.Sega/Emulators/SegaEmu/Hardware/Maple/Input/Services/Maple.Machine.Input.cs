namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public sealed partial class MapleMachine
{

    public (int X, int Y, bool Pressed) ReadAbsolutePointer(int port)
    {
        MapleInputState input = this.Configuration.InputState[port];
        return (input.AbsolutePosition.X, input.AbsolutePosition.Y, (input.MouseButtons & 4) == 0);
    }


    public void SetAbsolutePointer(int port, int x, int y)
    {
        MapleInputState input = this.Configuration.InputState[port];
        input.AbsolutePosition.X = x;
        input.AbsolutePosition.Y = y;
    }



    public (uint Keys, short X, short Y, ushort LeftTrigger, ushort RightTrigger) ReadControllerInput(int port)
    {
        MapleInputState input = this.Configuration.InputState[port];
        return (input.Keys,
            input.FullAxes[(int)PlainJoystickAxis.X1],
            input.FullAxes[(int)PlainJoystickAxis.Y1],
            input.HalfAxes[(int)PlainJoystickTrigger.L],
            input.HalfAxes[(int)PlainJoystickTrigger.R]);
    }


    public (short X, short Y) ReadSecondaryStick(int port)
    {
        var axes = this.Configuration.InputState[port].FullAxes;
        return (axes[(int)PlainJoystickAxis.X2], axes[(int)PlainJoystickAxis.Y2]);
    }


    public short ReadThirdHorizontalAxis(int port) =>
        this.Configuration.InputState[port].FullAxes[(int)PlainJoystickAxis.X3];


    public void SetThirdHorizontalAxis(int port, short value) =>
        this.Configuration.InputState[port].FullAxes[(int)PlainJoystickAxis.X3] = value;


    public void SetControllerInput(int port, uint keys, short x, short y, ushort leftTrigger, ushort rightTrigger,
        short secondaryX = 0, short secondaryY = 0)
    {
        MapleInputState input = this.Configuration.InputState[port];
        input.Keys = keys;
        input.FullAxes[(int)PlainJoystickAxis.X1] = x;
        input.FullAxes[(int)PlainJoystickAxis.Y1] = y;
        input.FullAxes[(int)PlainJoystickAxis.X2] = secondaryX;
        input.FullAxes[(int)PlainJoystickAxis.Y2] = secondaryY;
        input.HalfAxes[(int)PlainJoystickTrigger.L] = leftTrigger;
        input.HalfAxes[(int)PlainJoystickTrigger.R] = rightTrigger;
    }

    public void SetMultiboardSlaves(int count) => this.Settings.MultiboardSlaves = count;

}
