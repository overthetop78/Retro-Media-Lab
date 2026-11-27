namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal enum MapleDeviceType
{
    SegaController = 0,
    SegaVmu = 1,
    Microphone = 2,
    PurupuruPack = 3,
    AsciiStick = 4,
    Keyboard = 5,
    Mouse = 6,
    LightGun = 7,
    TwinStick = 8,
    NaomiJamma = 9,
    None = 10,
    RfidReaderWriter = 11,
    MaracasController = 12,
    FishingController = 13,
    PopnMusicController = 14,
    RacingController = 15,
    DenshaDeGoController = 16,
    Dreameye = 17,
    SegaControllerXl = 18,
    DreamParaParaController = 19,
    Count
}

internal enum PlainJoystickAxis
{
    X1 = 0,
    Y1 = 1,
    X2 = 2,
    Y2 = 3,
    X3 = 4,
    Y3 = 5,
    Count = 6
}

internal enum PlainJoystickTrigger
{
    L = 0,
    R = 1,
    L2 = 2,
    R2 = 3,
    Count = 4
}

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

internal sealed class MapleInputState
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

    internal sealed class KeyboardState
    {
        internal byte Shift;
        internal readonly byte[] Keys = new byte[6];
    }

    internal uint Keys = uint.MaxValue;
    internal readonly ushort[] HalfAxes = new ushort[(int)PlainJoystickTrigger.Count];
    internal readonly short[] FullAxes = new short[(int)PlainJoystickAxis.Count];
    internal byte MouseButtons = byte.MaxValue;
    internal AbsoluteCoordinates AbsolutePosition = new() { X = -1, Y = -1 };
    internal RelativeCoordinates RelativePosition;
    internal readonly KeyboardState Keyboard = new();

    internal MapleInputState() => Array.Clear(Keyboard.Keys);
}

internal static partial class MapleConfiguration
{
    internal static int GetPortCount(MapleDeviceType type) => type switch
    {
        MapleDeviceType.SegaController or MapleDeviceType.SegaControllerXl => 2,
        MapleDeviceType.LightGun or MapleDeviceType.TwinStick or MapleDeviceType.AsciiStick
            or MapleDeviceType.RacingController => 1,
        _ => 0
    };
}
