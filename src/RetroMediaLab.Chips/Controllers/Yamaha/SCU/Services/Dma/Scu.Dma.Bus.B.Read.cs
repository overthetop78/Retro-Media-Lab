using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private static void GetWriteAddFromB(ref QueuedDma dma)
    {
        switch (dma.AddSetting)
        {
            case 0:
                break;
            case 1:
                if ((dma.NumWritten % 8) == 0)
                    dma.WriteAddress += 4;
                break;
            case 2:
                if ((dma.NumWritten % 4) == 0)
                    dma.WriteAddress += 4;
                break;
            case 3:
                if ((dma.NumWritten % 4) == 0)
                    dma.WriteAddress += 8;
                break;
            case 4:
                if ((dma.NumWritten % 4) == 0)
                    dma.WriteAddress += 16;
                break;
            case 5:
                if ((dma.NumWritten % 4) == 0)
                    dma.WriteAddress += 32;
                break;
            case 6:
                if ((dma.NumWritten % 4) == 0)
                    dma.WriteAddress += 64;
                break;
            case 7:
                if ((dma.NumWritten % 4) == 0)
                    dma.WriteAddress += 128;
                break;
        }
    }

    private void DoWriteFromB(ref QueuedDma dma)
    {
        if (dma.SecondWord == 0)
        {
            dma.Buffer = (uint)_bus.ReadWord(dma.ReadAddress) << 16;
            dma.SecondWord = 1;
            dma.Count -= 2;
            dma.NumWritten += 2;
        }
        else
        {
            dma.Buffer |= _bus.ReadWord(dma.ReadAddress + 2);
            _bus.WriteLong(dma.WriteAddress, dma.Buffer);
            dma.ReadAddress += 4;
            dma.Count -= 2;
            dma.NumWritten += 2;
            dma.SecondWord = 0;
            GetWriteAddAToCpu(ref dma);
        }
    }

    private void ScuDmaTickFromB(ref QueuedDma dma)
    {
        if (_bus.CheckWait(dma.ReadAddress, 1))
            return;
        if (dma.CountMod4 == 0)
        {
            DoWriteFromB(ref dma);
        }
        else if (dma.CountMod4 == 1)
        {
            if (dma.Count == 1)
            {
                byte value = _bus.ReadByte(dma.ReadAddress);
                _bus.WriteByte(dma.WriteAddress, value);
                dma.Count = 0;
            }
            else
            {
                DoWriteFromB(ref dma);
            }
        }
        else if (dma.CountMod4 == 2)
        {
            if (dma.Count == 2)
            {
                ushort word = _bus.ReadWord(dma.ReadAddress);
                _bus.WriteWord(dma.WriteAddress, word);
                dma.Count = 0;
            }
            else
                DoWriteFromB(ref dma);
        }
        else if (dma.CountMod4 == 3)
        {
            if (dma.Count == 3)
            {
                byte value;
                ushort word = _bus.ReadWord(dma.ReadAddress);
                _bus.WriteWord(dma.WriteAddress, word);
                value = _bus.ReadByte(dma.ReadAddress + 2);
                _bus.WriteByte(dma.WriteAddress + 2, value);
                dma.Count = 0;
            }
            else
            {
                DoWriteFromB(ref dma);
            }
        }

        CheckDmaFinished(ref dma);
    }
}
