namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal interface IMapleArcadeDevices
{
    MapleArcadeInputProfile? Inputs { get; }
    byte[]? DefaultEeprom { get; }
    void InsertCard(int player);
    void InitializeDerbyCards();
    void Print(byte value);
}
