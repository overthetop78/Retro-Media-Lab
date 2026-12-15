namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public interface IHollyMapleBus
{
    IHollyMapleDevice? ResolveDevice(uint bus, uint recipient, out uint port);

    IHollyMapleDevice? GetMainDevice(uint bus);

    void PrepareTransfer();
    void Reset(bool hard);
    void Terminate();
}
