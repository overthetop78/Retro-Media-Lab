using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{

    public void WriteBus(
        bool selected, bool dmaAcknowledge,
        int register, byte value)
    {
        if (dmaAcknowledge)
        {
            if (_resetAsserted)
                return;

            if (selected)
            {
                Write(4, value);
                return;
            }

            if (Drq && CanWriteTransfer)
                Write(4, value);

            return;
        }

        if (selected)
            BufferBusWrite(register & Intel8271Constants.RegisterMask, value);
    }
}
