using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private static void GetWriteAddB(ref QueuedDma dma)
    {
        switch (dma.AddSetting)
        {
            case 0:
                break;
            case 1:
                dma.WriteAddress += 2;
                break;
            case 2:
                dma.WriteAddress += 4;
                break;
            case 3:
                dma.WriteAddress += 8;
                break;
            case 4:
                dma.WriteAddress += 16;
                break;
            case 5:
                dma.WriteAddress += 32;
                break;
            case 6:
                dma.WriteAddress += 64;
                break;
            case 7:
                dma.WriteAddress += 128;
                break;
        }
    }

    private void DoWritesB(ref QueuedDma dma)
    {
        if (dma.SecondWord == 0)
        {
            dma.Buffer = _bus.ReadLong(dma.ReadAddress);
            _bus.WriteWord(dma.WriteAddress, unchecked((ushort)(dma.Buffer >> 16)));
            dma.SecondWord = 1;
            dma.Count -= 2;
            dma.NumWritten += 2;
            GetWriteAddB(ref dma);
        }
        else
        {
            _bus.WriteWord(dma.WriteAddress, unchecked((ushort)(dma.Buffer & 0xffff)));
            dma.ReadAddress += dma.ReadAdd;
            dma.Count -= 2;
            dma.NumWritten += 2;
            dma.SecondWord = 0;
            GetWriteAddB(ref dma);
        }
    }

    private void ScuDmaTickToB(ref QueuedDma dma)
    {
        if (_bus.CheckWait(dma.ReadAddress, 2))
            return;
        if (dma.CountMod4 == 0)
        {
            DoWritesB(ref dma);
        }
        else if (dma.CountMod4 == 1)
        {
            if ((dma.OriginalCount >= 0x5) && (dma.AddSetting >= 2) && dma.Count == 1)
            {
                _bus.WriteByte(dma.WriteAddress, unchecked((byte)((dma.Buffer >> 8) & 0xff)));
                _bus.WriteByte(dma.WriteAddress + 2, 0x90);
                dma.Count = 0;
            }
            else if (dma.Count == 1 && dma.OriginalCount > 1 && dma.AddSetting == 0)
            {
                _ = _bus.ReadByte(dma.ReadAddress);
                _bus.WriteByte(dma.WriteAddress + 2, 0x90);
                dma.Count = 0;
            }
            else if (dma.Count == 1)
            {
                byte value = _bus.ReadByte(dma.ReadAddress);
                _bus.WriteByte(dma.WriteAddress, value);
                dma.Count = 0;
            }
            else
            {
                DoWritesB(ref dma);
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
                DoWritesB(ref dma);
        }
        else if (dma.CountMod4 == 3)
        {
            if (dma.Count == 3 && dma.OriginalCount > 3)
            {
                dma.Buffer = _bus.ReadLong(dma.ReadAddress);
                _bus.WriteWord(dma.WriteAddress, unchecked((ushort)(dma.Buffer >> 16)));
                GetWriteAddB(ref dma);
                _bus.WriteByte(dma.WriteAddress, unchecked((byte)((dma.Buffer >> 8) & 0xFF)));
                dma.Count = 0;
            }
            else if (dma.Count == 3)
            {
                dma.Buffer = _bus.ReadLong(dma.ReadAddress);
                _bus.WriteWord(dma.WriteAddress, unchecked((ushort)(dma.Buffer >> 16)));
                GetWriteAddB(ref dma);
                _bus.WriteByte(dma.WriteAddress, unchecked((byte)((dma.Buffer >> 8) & 0xFF)));
                dma.Count = 0;
            }
            else
            {
                DoWritesB(ref dma);
            }
        }

        CheckDmaFinished(ref dma);
    }
}
