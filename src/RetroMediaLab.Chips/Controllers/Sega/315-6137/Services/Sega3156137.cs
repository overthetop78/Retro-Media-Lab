namespace RetroMediaLab.Chips.Controllers.Sega.Chip3156137;

public sealed partial class Sega3156137
{
    private readonly ISega3156137Bus _bus;

    public Sega3156137(ISega3156137Bus bus)
    {
        ArgumentNullException.ThrowIfNull(bus);
        _bus = bus;
    }

    public byte ReadRegister(byte address)
        => _bus.ReadModemRegister((byte)(address & RegisterAddressMask));

    public void WriteRegister(byte address, byte value)
        => _bus.WriteModemRegister((byte)(address & RegisterAddressMask), value);

    public void SetModemReset(bool asserted) => _bus.SetModemReset(asserted);

    public void SetModemInterrupt(bool asserted) => _bus.SetInterrupt(asserted);
}
