namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class MapleConfigMap(MapleDevice device)
{
    private readonly MapleDevice _device = device;

    internal bool InvertMouseY;

}

internal sealed partial class MapleConfigMap
{

    private static byte GetBtFromSgn(short value) => (byte)((value + 32768) >> 8);


    private uint PlayerNumber() => _device.PlayerNumber;

}
