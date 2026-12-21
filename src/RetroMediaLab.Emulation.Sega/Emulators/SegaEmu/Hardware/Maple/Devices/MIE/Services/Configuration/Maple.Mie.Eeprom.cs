namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed unsafe partial class MapleMieImpl
{

    private string GetEepromPath() => Machine.Settings.Naomi.Slave ? "" :
        Machine.Storage.GetArcadeFlashPath() + (_derby ? "-main.eeprom" : ".eeprom");

}

internal sealed partial class MapleArcadeDevices
{
    internal byte[]? Eeprom;

}
