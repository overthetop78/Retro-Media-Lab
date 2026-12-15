using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private void ScuDma(DmaInfo dma)
    {
        byte readAdd, writeAdd;
        if ((dma.AddValue & 0x100) != 0)
            readAdd = 4;
        else
            readAdd = 0;
        switch (dma.AddValue & 0x7)
        {
            case 0x0:
                writeAdd = 0;
                break;
            case 0x1:
                writeAdd = 2;
                break;
            case 0x2:
                writeAdd = 4;
                break;
            case 0x3:
                writeAdd = 8;
                break;
            case 0x4:
                writeAdd = 16;
                break;
            case 0x5:
                writeAdd = 32;
                break;
            case 0x6:
                writeAdd = 64;
                break;
            case 0x7:
                writeAdd = 128;
                break;
            default:
                writeAdd = 0;
                break;
        }

        if ((dma.ModeAddressUpdate & 0x1000000) != 0)
        {
            while (true)
            {
                uint transferSize = _bus.ReadLong(dma.WriteAddress);
                uint writeAddress = _bus.ReadLong(dma.WriteAddress + 4);
                uint readAddress = _bus.ReadLong(dma.WriteAddress + 8);
                DoDma(readAddress & 0x7FFFFFFF, readAdd, writeAddress, writeAdd, transferSize);
                if ((readAddress & 0x80000000) != 0)
                    break;
                dma.WriteAddress += 12;
            }

            switch (dma.Mode)
            {
                case 0:
                    SendLevel0DmaEnd();
                    break;
                case 1:
                    SendLevel1DmaEnd();
                    break;
                case 2:
                    SendLevel2DmaEnd();
                    break;
            }
        }
        else
        {
            if (dma.Mode > 0)
            {
                dma.TransferNumber &= 0xFFF;
                if (dma.TransferNumber == 0)
                    dma.TransferNumber = 0x1000;
            }
            else
            {
                if (dma.TransferNumber == 0)
                    dma.TransferNumber = 0x100000;
            }

            DoDma(dma.ReadAddress, readAdd, dma.WriteAddress, writeAdd, dma.TransferNumber);
            switch (dma.Mode)
            {
                case 0:
                    SendLevel0DmaEnd();
                    break;
                case 1:
                    SendLevel1DmaEnd();
                    break;
                case 2:
                    SendLevel2DmaEnd();
                    break;
            }
        }
    }
}
