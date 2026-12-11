namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

public interface IMapleBus
{
    MapleDevice? ResolveDevice(uint bus, uint recipient, out uint port);
    MapleDevice? GetMainDevice(uint bus);
    void PrepareTransfer();
    void Reset(bool hard);
    void Terminate();
}
