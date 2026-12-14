namespace RetroMediaLab.Chips.Controllers.Sega.Chip3156137;

public interface ISega3156137Bus
{
    byte ReadModemRegister(byte address);
    void WriteModemRegister(byte address, byte value);
    void SetModemReset(bool asserted);
    void SetInterrupt(bool asserted);
}
