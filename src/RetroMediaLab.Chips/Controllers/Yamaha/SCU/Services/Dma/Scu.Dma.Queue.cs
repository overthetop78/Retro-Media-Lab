using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private bool ScuActiveDmaExists()
    {
        int i = 0;
        for (i = 0; i < 16; i++)
        {
            if (_dmaQueue[i].Status == DmaStatusActive)
                return true;
        }

        return false;
    }

    private void ScuEnqueueDma(ref QueuedDma dma, uint readReg, uint writeReg, uint countReg, uint addReg, uint modeReg, int level)
    {
        dma = default;
        dma.ReadAddress = readReg;
        dma.WriteAddress = writeReg;
        dma.IndirectAddress = writeReg;
        dma.AddSetting = (int)(addReg & 0x7);
        dma.WriteAdd = GetWriteAddValue(addReg & 0x7);
        dma.IsIndirect = (int)((modeReg >> 24) & 1);
        dma.ReadAddrUpdate = (int)((modeReg >> 16) & 1);
        dma.WriteAddrUpdate = (int)((modeReg >> 8) & 1);
        dma.StartingFactor = (int)(modeReg & 7);
        dma.OriginalCount = dma.Count = countReg;
        dma.Level = level;
        if (dma.IsIndirect != 0)
            DmaReadIndirect(ref dma);
        dma.CountMod4 = (int)(dma.Count % 4);
        dma.Status = dma.StartingFactor == 7 ? DmaStatusQueued : DmaStatusWaitingFactor;
        if (((addReg >> 8) & 1) != 0)
            dma.ReadAdd = 4;
        dma.BusType = GetBusType(dma.ReadAddress, dma.WriteAddress);
        if (dma.IsIndirect == 0)
        {
            if (dma.Level > 0)
            {
                dma.Count &= 0xFFF;
                if (dma.Count == 0)
                    dma.Count = 0x1000;
            }
            else
            {
                if (dma.Count == 0)
                    dma.Count = 0x100000;
            }
        }

        ScuDmaSortActivate(ref dma);
    }

    private void ScuInsertDma(uint readReg, uint writeReg, uint countReg, uint addReg, uint modeReg, int level)
    {
        int i = 0;
        for (i = 0; i < 16; i++)
        {
            if (_dmaQueue[i].Status == DmaStatusFinished)
            {
                ScuEnqueueDma(ref _dmaQueue[i], readReg, writeReg, countReg, addReg, modeReg, level);
                break;
            }
        }

        ScuSortDma();
    }
}
