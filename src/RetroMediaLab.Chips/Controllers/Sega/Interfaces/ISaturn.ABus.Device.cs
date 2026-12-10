namespace RetroMediaLab.Chips.Controllers.Sega.Interfaces;

public interface ISaturnABusDevice
{
    ushort ReadWord(uint address);
    uint ReadLong(uint address);
    void WriteWord(uint address, ushort value);
    void WriteLong(uint address, uint value);
}
