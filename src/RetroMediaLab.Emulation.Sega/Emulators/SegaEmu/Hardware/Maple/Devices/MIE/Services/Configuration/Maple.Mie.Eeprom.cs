namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed unsafe partial class MapleMieImpl
{

    private string GetEepromPath() => MapleSettings.Naomi.Slave ? "" :
        MapleHostStorage.GetArcadeFlashPath() + (_derby ? "-main.eeprom" : ".eeprom");

}

internal static partial class MapleDevices
{
    internal static byte[]? Eeprom;

}
