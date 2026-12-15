using System;

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;
public sealed partial class Scu
{
    private void ScuDmaTickDsp(ref QueuedDma dma)
    {
        DspRegisters sc = _dsp;
        if (dma.DspDmaType == 1)
        {
            if (_bus.CheckWait(dma.DspAddress, 2))
                return;
            sc.MD[dma.DspBank, dma.Ct] = _bus.ReadLong(dma.DspAddress);
            dma.Ct++;
            dma.Ct &= 0x3F;
            if (dma.DspBus == DspCpuBus || dma.DspBus == DspABus)
            {
                switch (dma.DspAddSetting)
                {
                    case 0:
                    case 1:
                    case 4:
                    case 5:
                        break;
                    case 2:
                    case 3:
                    case 6:
                    case 7:
                        dma.DspAddress += 4;
                        break;
                    default:
                        break;
                }
            }
            else
                dma.DspAddress += 4;
            dma.Count--;
        }
        else if (dma.DspDmaType == 2 || dma.DspDmaType == 4)
        {
            if (dma.DspBus == DspABus || dma.DspBus == DspCpuBus)
            {
                uint value = sc.MD[dma.DspBank, dma.Ct];
                _bus.WriteLong(dma.DspAddress, value);
                switch (dma.DspAddSetting)
                {
                    case 0:
                        break;
                    case 1:
                        if ((dma.NumWritten & 1) != 0)
                            dma.DspAddress += 4;
                        dma.NumWritten++;
                        break;
                    case 2:
                        dma.DspAddress += 4;
                        break;
                    case 3:
                        dma.DspAddress += 8;
                        break;
                    case 4:
                        dma.DspAddress += 16;
                        break;
                    case 5:
                        dma.DspAddress += 32;
                        break;
                    case 6:
                        dma.DspAddress += 64;
                        break;
                    case 7:
                        dma.DspAddress += 128;
                        break;
                    default:
                        break;
                }
            }
            else
            {
                uint value = sc.MD[dma.DspBank, dma.Ct];
                _bus.WriteWord(dma.DspAddress, (ushort)(value >> 16));
                dma.DspAddress += (uint)(dma.DspAdd << 1);
                _bus.WriteWord(dma.DspAddress, unchecked((ushort)value));
                dma.DspAddress += (uint)(dma.DspAdd << 1);
            }

            dma.Ct++;
            dma.Ct &= 0x3F;
            dma.Count--;
        }
        else if (dma.DspDmaType == 3)
        {
            if (dma.DspBank > 3)
            {
                InvalidateDspProgram();
                sc.ProgramRam[dma.ProgramRamCounter] = _bus.ReadLong(dma.DspAddress);
                dma.ProgramRamCounter = unchecked((byte)(dma.ProgramRamCounter + 1));
                dma.DspAddress += (uint)dma.DspAdd << 1;
                dma.Count--;
            }
            else
            {
                if (_bus.CheckWait(dma.DspAddress, 2))
                    return;
                sc.MD[dma.DspBank, dma.Ct] = _bus.ReadLong(dma.DspAddress);
                dma.Ct++;
                dma.Ct &= 0x3F;
                if (dma.DspBus == DspCpuBus || dma.DspBus == DspABus)
                {
                    switch (dma.DspAddSetting)
                    {
                        case 0:
                        case 1:
                        case 4:
                        case 5:
                            break;
                        case 2:
                        case 3:
                        case 6:
                        case 7:
                            dma.DspAddress += 4;
                            break;
                        default:
                            break;
                    }
                }
                else
                    dma.DspAddress += (uint)(dma.DspAdd);
                dma.Count--;
            }
        }

        CheckDspDmaFinished(ref dma);
    }
}
