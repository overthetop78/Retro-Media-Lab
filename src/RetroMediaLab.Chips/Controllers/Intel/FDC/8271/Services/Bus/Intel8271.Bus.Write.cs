
namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    public void WriteBus(bool selected, bool dmaAcknowledge, int register, byte value)
    {
        if (dmaAcknowledge) Write(4, value);
        else if (selected) BufferBusWrite(register & 3, value);
    }
}
