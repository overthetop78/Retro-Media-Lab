using System;

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;
public sealed partial class Scu
{
    private static int DspGetBus(uint address)
    {
        if (IsABus(address))
            return DspABus;
        if (IsBBus(address))
            return DspBBus;
        return DspCpuBus;
    }

    private void ScuInsertDspDma(ref QueuedDma dma)
    {
        if (dma.Count == 0)
            dma.Count = dma.DspOrigCount = 256;
        dma.DspBus = DspGetBus(dma.DspAddress);
        _registers.DSTA |= 1;
        if (dma.DspBank < 4)
        {
            dma.Ct = (byte)(_dsp.CT[dma.DspBank] & 0x3F);
            _dsp.CT[dma.DspBank] = (byte)((dma.Ct + dma.Count) & 0x3F);
        }

        for (int i = 0; i < _dmaQueue.Length; i++)
        {
            if (_dmaQueue[i].Status == DmaStatusFinished)
            {
                _dmaQueue[i] = dma;
                break;
            }
        }

        ScuDmaSortActivate(ref dma);
    }

    private void SetDsta(uint address)
    {
        if (IsABus(address))
            _registers.DSTA |= 0x500000;
        else if (IsBBus(address))
            _registers.DSTA |= 0x600000;
    }

    private void DspDma01(uint inst)
    {
        uint imm = inst & 0xFF;
        uint sel = (inst >> 8) & 3;
        uint add = 0;
        uint i;
        uint aBusCheck;
        switch (((inst >> 15) & 0x07))
        {
            case 0:
                add = 0;
                break;
            case 1:
                add = 1;
                break;
            case 2:
                add = 2;
                break;
            case 3:
                add = 4;
                break;
            case 4:
                add = 8;
                break;
            case 5:
                add = 16;
                break;
            case 6:
                add = 32;
                break;
            case 7:
                add = 64;
                break;
        }

        if (_useDmaTiming)
        {
            QueuedDma dma = default;
            dma.IsDsp = 1;
            dma.DspDmaType = 1;
            dma.DspAdd = (int)add;
            dma.DspAddSetting = (byte)((inst >> 15) & 0x07);
            dma.DspBank = (int)sel;
            dma.Count = dma.DspOrigCount = imm;
            dma.DspAddress = _dsp.RA0 << 2;
            dma.Status = DmaStatusQueued;
            dma.Level = 3;
            SetDsta(_dsp.RA0 << 2);
            if (((inst >> 11) & 0x0F) != 0x08)
                AdjustRa0Wa0(ref dma);
            ScuInsertDspDma(ref dma);
            _dsp.ProgControlPort.T0 = 1;
            return;
        }

        aBusCheck = ((_dsp.RA0 << 2) & 0x0FF00000);
        if (aBusCheck >= 0x02000000 && aBusCheck < 0x05900000)
        {
            if (add > 1)
            {
                add = 1;
            }

            for (i = 0; i < imm; i++)
            {
                _dsp.MD[sel, _dsp.CT[sel] & 0x3F] = _bus.ReadLong((_dsp.RA0 << 2));
                _dsp.CT[sel]++;
                _dsp.CT[sel] &= 0x3F;
                _dsp.RA0 += add;
            }
        }
        else
        {
            for (i = 0; i < imm; i++)
            {
                _dsp.MD[sel, _dsp.CT[sel] & 0x3F] = _bus.ReadLong((_dsp.RA0 << 2));
                _dsp.CT[sel]++;
                _dsp.CT[sel] &= 0x3F;
                _dsp.RA0 += (add >> 1);
            }
        }

        _dsp.ProgControlPort.T0 = 0;
    }

    private void DspDma02(uint inst)
    {
        uint imm = inst & 0xFF;
        uint sel = ((inst >> 8) & 0x03);
        uint add = 0;
        uint i;
        switch (((inst >> 15) & 0x07))
        {
            case 0:
                add = 0;
                break;
            case 1:
                add = 1;
                break;
            case 2:
                add = 2;
                break;
            case 3:
                add = 4;
                break;
            case 4:
                add = 8;
                break;
            case 5:
                add = 16;
                break;
            case 6:
                add = 32;
                break;
            case 7:
                add = 64;
                break;
        }

        if (_useDmaTiming)
        {
            QueuedDma dma = default;
            dma.IsDsp = 1;
            dma.DspDmaType = 2;
            dma.DspAdd = (int)add;
            dma.DspBank = (int)sel;
            dma.DspAddSetting = (byte)((inst >> 15) & 0x07);
            dma.Count = dma.DspOrigCount = imm;
            dma.DspAddress = _dsp.WA0 << 2;
            dma.Status = DmaStatusQueued;
            dma.Level = 3;
            if (((inst >> 10) & 0x1F) != 0x14)
                AdjustRa0Wa0(ref dma);
            SetDsta(_dsp.WA0 << 2);
            ScuInsertDspDma(ref dma);
            _dsp.ProgControlPort.T0 = 1;
            return;
        }

        if (add != 1)
        {
            for (i = 0; i < imm; i++)
            {
                uint value = _dsp.MD[sel, _dsp.CT[sel] & 0x3F];
                uint address = (_dsp.WA0 << 2);
                _bus.WriteLong(address, value);
                _dsp.CT[sel]++;
                _dsp.WA0 += add >> 1;
                _dsp.CT[sel] &= 0x3F;
            }
        }
        else
        {
            for (i = 0; i < imm; i++)
            {
                uint value = _dsp.MD[sel, _dsp.CT[sel] & 0x3F];
                uint address = (_dsp.WA0 << 2);
                _bus.WriteLong(address, value);
                _dsp.CT[sel]++;
                _dsp.CT[sel] &= 0x3F;
                _dsp.WA0 += 1;
            }
        }

        _dsp.ProgControlPort.T0 = 0;
    }

    private static void DetermineABusAdd(ref QueuedDma dma, uint inst)
    {
        if (IsABus(dma.DspAddress))
        {
            if (((inst >> 15) & 1) == 0)
                dma.DspAdd = 0;
        }
    }

    private void DspDma03(uint inst)
    {
        uint count = 0;
        uint i;
        uint add = 0;
        uint sel;
        uint aBusCheck;
        switch ((inst & 0x7))
        {
            case 0x00:
                count = _dsp.MD[0, _dsp.CT[0] & 0x3F];
                break;
            case 0x01:
                count = _dsp.MD[1, _dsp.CT[1] & 0x3F];
                break;
            case 0x02:
                count = _dsp.MD[2, _dsp.CT[2] & 0x3F];
                break;
            case 0x03:
                count = _dsp.MD[3, _dsp.CT[3] & 0x3F];
                break;
            case 0x04:
                count = _dsp.MD[0, _dsp.CT[0] & 0x3F];
                _dsp.CT[0]++;
                _dsp.CT[0] &= 0x3F;
                break;
            case 0x05:
                count = _dsp.MD[1, _dsp.CT[1] & 0x3F];
                _dsp.CT[1]++;
                _dsp.CT[1] &= 0x3F;
                break;
            case 0x06:
                count = _dsp.MD[2, _dsp.CT[2] & 0x3F];
                _dsp.CT[2]++;
                _dsp.CT[2] &= 0x3F;
                break;
            case 0x07:
                count = _dsp.MD[3, _dsp.CT[3] & 0x3F];
                _dsp.CT[3]++;
                _dsp.CT[3] &= 0x3F;
                break;
        }

        switch (((inst >> 15) & 0x07))
        {
            case 0:
                add = 0;
                break;
            case 1:
                add = 1;
                break;
            case 2:
                add = 2;
                break;
            case 3:
                add = 4;
                break;
            case 4:
                add = 8;
                break;
            case 5:
                add = 16;
                break;
            case 6:
                add = 32;
                break;
            case 7:
                add = 64;
                break;
        }

        sel = (inst >> 8) & 3;
        aBusCheck = ((_dsp.RA0 << 2) & 0x0FF00000);
        if (aBusCheck >= 0x02000000 && aBusCheck < 0x05900000)
        {
            if (add > 1)
            {
                add = 1;
            }

            for (i = 0; i < count; i++)
            {
                _dsp.MD[sel, _dsp.CT[sel] & 0x3F] = _bus.ReadLong((_dsp.RA0 << 2));
                _dsp.CT[sel]++;
                _dsp.CT[sel] &= 0x3F;
                _dsp.RA0 += add;
            }
        }
        else
        {
            for (i = 0; i < count; i++)
            {
                _dsp.MD[sel, _dsp.CT[sel] & 0x3F] = _bus.ReadLong((_dsp.RA0 << 2));
                _dsp.CT[sel]++;
                _dsp.CT[sel] &= 0x3F;
                _dsp.RA0 += (add >> 1);
            }
        }

        _dsp.ProgControlPort.T0 = 0;
    }

    private void DspDma04(uint inst)
    {
        uint count = 0;
        uint add = 0;
        uint sel = ((inst >> 8) & 0x03);
        uint i;
        switch ((inst & 0x7))
        {
            case 0x00:
                count = _dsp.MD[0, _dsp.CT[0] & 0x3F];
                break;
            case 0x01:
                count = _dsp.MD[1, _dsp.CT[1] & 0x3F];
                break;
            case 0x02:
                count = _dsp.MD[2, _dsp.CT[2] & 0x3F];
                break;
            case 0x03:
                count = _dsp.MD[3, _dsp.CT[3] & 0x3F];
                break;
            case 0x04:
                count = _dsp.MD[0, _dsp.CT[0] & 0x3F];
                _dsp.CT[0]++;
                _dsp.CT[0] &= 0x3F;
                break;
            case 0x05:
                count = _dsp.MD[1, _dsp.CT[1] & 0x3F];
                _dsp.CT[1]++;
                _dsp.CT[1] &= 0x3F;
                break;
            case 0x06:
                count = _dsp.MD[2, _dsp.CT[2] & 0x3F];
                _dsp.CT[2]++;
                _dsp.CT[2] &= 0x3F;
                break;
            case 0x07:
                count = _dsp.MD[3, _dsp.CT[3] & 0x3F];
                _dsp.CT[3]++;
                _dsp.CT[3] &= 0x3F;
                break;
        }

        switch (((inst >> 15) & 0x07))
        {
            case 0:
                add = 0;
                break;
            case 1:
                add = 1;
                break;
            case 2:
                add = 2;
                break;
            case 3:
                add = 4;
                break;
            case 4:
                add = 8;
                break;
            case 5:
                add = 16;
                break;
            case 6:
                add = 32;
                break;
            case 7:
                add = 64;
                break;
        }

        if (_useDmaTiming)
        {
            QueuedDma dma = default;
            dma.IsDsp = 1;
            dma.DspDmaType = 4;
            dma.DspAdd = (int)add;
            dma.DspBank = (int)sel;
            dma.DspAddSetting = (byte)((inst >> 15) & 0x07);
            dma.Count = dma.DspOrigCount = count;
            dma.DspAddress = _dsp.WA0 << 2;
            dma.Status = DmaStatusQueued;
            dma.Level = 3;
            DetermineABusAdd(ref dma, inst);
            if (((inst >> 10) & 0x1F) != 0x1C)
                AdjustRa0Wa0(ref dma);
            SetDsta(_dsp.WA0 << 2);
            ScuInsertDspDma(ref dma);
            _dsp.ProgControlPort.T0 = 1;
            return;
        }

        for (i = 0; i < count; i++)
        {
            uint value = _dsp.MD[sel, _dsp.CT[sel] & 0x3F];
            uint address = (_dsp.WA0 << 2);
            _bus.WriteLong(address, value);
            _dsp.CT[sel]++;
            _dsp.CT[sel] &= 0x3F;
            _dsp.WA0 += add;
        }

        _dsp.ProgControlPort.T0 = 0;
    }

    private void DspDma05(uint inst)
    {
        uint saveRa0 = _dsp.RA0;
        DspDma01(inst);
        _dsp.RA0 = saveRa0;
    }

    private void DspDma06(uint inst)
    {
        uint saveWa0 = _dsp.WA0;
        DspDma02(inst);
        _dsp.WA0 = saveWa0;
    }

    private void DspDma07(uint inst)
    {
        uint saveRa0 = _dsp.RA0;
        DspDma03(inst);
        _dsp.RA0 = saveRa0;
    }

    private void DspDma08(uint inst)
    {
        uint saveWa0 = _dsp.WA0;
        DspDma04(inst);
        _dsp.WA0 = saveWa0;
    }
}
