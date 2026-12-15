using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private void AdjustRa0Wa0(ref QueuedDma dma)
    {
        DspRegisters sc = _dsp;
        bool isABus = ((dma.DspAddress & 0x0F000000) >= 0x02000000 && (dma.DspAddress & 0x0FF00000) <= 0x05800000);
        bool isCBus = (dma.DspAddress & 0x0F000000) == 0x06000000;
        if (dma.DspDmaType == 1 || dma.DspDmaType == 3)
        {
            switch (dma.DspAddSetting)
            {
                case 0:
                case 1:
                case 4:
                case 5:
                    _dspHardware.RA0 += 1;
                    break;
                case 2:
                case 3:
                case 6:
                case 7:
                    _dspHardware.RA0 += dma.DspOrigCount;
                    break;
                default:
                    break;
            }
        }
        else if (dma.DspDmaType == 2 || dma.DspDmaType == 4)
        {
            if (isCBus || isABus)
            {
                switch (dma.DspAddSetting)
                {
                    case 0:
                        _dspHardware.WA0 += 1;
                        break;
                    case 1:
                        if (dma.DspOrigCount == 1 || dma.DspOrigCount == 2)
                            _dspHardware.WA0 += 1;
                        else
                            _dspHardware.WA0 += (dma.DspOrigCount >> 1) + 1;
                        break;
                    case 2:
                        _dspHardware.WA0 += dma.DspOrigCount;
                        break;
                    case 3:
                        _dspHardware.WA0 += (dma.DspOrigCount * 2) - 1;
                        break;
                    case 4:
                        _dspHardware.WA0 += (dma.DspOrigCount * 4) - 3;
                        break;
                    case 5:
                        _dspHardware.WA0 += (dma.DspOrigCount * 8) - 7;
                        break;
                    case 6:
                        _dspHardware.WA0 += (dma.DspOrigCount * 16) - 15;
                        break;
                    case 7:
                        _dspHardware.WA0 += (dma.DspOrigCount * 32) - 31;
                        break;
                    default:
                        break;
                }
            }
            else
            {
                switch (dma.DspAddSetting)
                {
                    case 0:
                        _dspHardware.WA0 += 1;
                        break;
                    case 1:
                        _dspHardware.WA0 += dma.DspOrigCount;
                        break;
                    case 2:
                        _dspHardware.WA0 += (dma.DspOrigCount * 2) - 1;
                        break;
                    case 3:
                        _dspHardware.WA0 += (dma.DspOrigCount * 4) - 3;
                        break;
                    case 4:
                        _dspHardware.WA0 += (dma.DspOrigCount * 8) - 7;
                        break;
                    case 5:
                        _dspHardware.WA0 += (dma.DspOrigCount * 16) - 15;
                        break;
                    case 6:
                        _dspHardware.WA0 += (dma.DspOrigCount * 32) - 31;
                        break;
                    case 7:
                        _dspHardware.WA0 += (dma.DspOrigCount * 64) - 63;
                        break;
                    default:
                        break;
                }
            }
        }
    }
}
