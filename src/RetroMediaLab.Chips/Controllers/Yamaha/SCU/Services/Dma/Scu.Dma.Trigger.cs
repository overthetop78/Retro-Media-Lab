using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private void CheckInterruptDma(uint id)
    {
        if ((_registers.D0EN & 0x100) != 0 && (_registers.D0MD & 7) == id)
        {
            StartDma(new DmaInfo { Mode = 0, ReadAddress = _registers.D0R, WriteAddress = _registers.D0W, TransferNumber = _registers.D0C, AddValue = _registers.D0AD, ModeAddressUpdate = _registers.D0MD, });
            _registers.D0EN = 0;
        }

        if ((_registers.D1EN & 0x100) != 0 && (_registers.D1MD & 7) == id)
        {
            StartDma(new DmaInfo { Mode = 1, ReadAddress = _registers.D1R, WriteAddress = _registers.D1W, TransferNumber = _registers.D1C, AddValue = _registers.D1AD, ModeAddressUpdate = _registers.D1MD, });
            _registers.D1EN = 0;
        }

        if ((_registers.D2EN & 0x100) != 0 && (_registers.D2MD & 7) == id)
        {
            StartDma(new DmaInfo { Mode = 2, ReadAddress = _registers.D2R, WriteAddress = _registers.D2W, TransferNumber = _registers.D2C, AddValue = _registers.D2AD, ModeAddressUpdate = _registers.D2MD, });
            _registers.D2EN = 0;
        }
    }

    private void StartDma(DmaInfo dma)
    {
        if (_useDmaTiming)
            ScuInsertDma(dma.ReadAddress, dma.WriteAddress, dma.TransferNumber, dma.AddValue, dma.ModeAddressUpdate | DmaStartFactorMask, dma.Mode);
        else
            ScuDma(dma);
    }
}
