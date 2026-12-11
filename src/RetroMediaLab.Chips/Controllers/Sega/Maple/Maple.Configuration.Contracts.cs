namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal sealed class PlainJoystickState
{
    internal uint Keys = uint.MaxValue;
    internal readonly byte[] Joy = new byte[(int)PlainJoystickAxis.Count];
    internal readonly byte[] Trigger = new byte[(int)PlainJoystickTrigger.Count];

    internal PlainJoystickState()
    {
        for (int i = 0; i < Joy.Length; i++)
            Joy[i] = 0x80;
        for (int i = 0; i < Trigger.Length; i++)
            Trigger[i] = 0;
    }
}

internal sealed partial class MapleConfigMap(MapleDevice device)
{
    private readonly MapleDevice _device = device;
    internal bool InvertMouseY;
}

public sealed class MapleInputState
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
