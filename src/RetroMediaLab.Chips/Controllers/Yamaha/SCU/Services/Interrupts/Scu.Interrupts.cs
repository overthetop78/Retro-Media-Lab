using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private void TestInterruptMask()
    {
        for (uint i = 0; i < _registers.NumberOfInterrupts; i++)
        {
            uint index = _registers.NumberOfInterrupts - 1 - i;
            ScuInterrupt interrupt = _registers.Interrupts[index];
            if ((_registers.IMS & interrupt.Mask) == 0)
            {
                _bus.RaiseInterrupt(interrupt.Vector, interrupt.Level);
                _registers.IST &= ~interrupt.StatusBit;
                for (uint j = index; j < _registers.NumberOfInterrupts - 1; j++)
                    _registers.Interrupts[j] = _registers.Interrupts[j + 1];
                _registers.NumberOfInterrupts--;
                break;
            }
        }
    }

    private void QueueInterrupt(byte vector, byte level, ushort mask, uint statusBit)
    {
        for (uint i = 0; i < _registers.NumberOfInterrupts; i++)
        {
            if (_registers.Interrupts[i].Vector == vector)
                return;
        }

        _registers.Interrupts[_registers.NumberOfInterrupts] = new ScuInterrupt(vector, level, mask, statusBit);
        _registers.NumberOfInterrupts++;
        for (uint i = 0; i < _registers.NumberOfInterrupts - 1; i++)
        {
            for (uint j = i + 1; j < _registers.NumberOfInterrupts; j++)
            {
                if (_registers.Interrupts[i].Level > _registers.Interrupts[j].Level)
                {
                    ScuInterrupt item = _registers.Interrupts[i];
                    _registers.Interrupts[i] = _registers.Interrupts[j];
                    _registers.Interrupts[j] = item;
                }
            }
        }
    }

    private void SendInterrupt(byte vector, byte level, ushort mask, uint statusBit)
    {
        if ((_registers.IMS & mask) == 0)
        {
            _bus.RaiseInterrupt(vector, level);
        }
        else
        {
            QueueInterrupt(vector, level, mask, statusBit);
            _registers.IST |= statusBit;
        }
    }

    public void SendVBlankIn()
    {
        SendInterrupt(ScuInterruptSources.VBlankInVector, ScuInterruptSources.VBlankInLevel, ScuInterruptSources.VBlankInMask, ScuInterruptSources.VBlankInStatus);
        CheckInterruptDma(0);
    }

    public void SendDspEnd()
    {
        SendInterrupt(ScuInterruptSources.DspEndVector, ScuInterruptSources.DspEndLevel, ScuInterruptSources.DspEndMask, ScuInterruptSources.DspEndStatus);
    }

    public void SendSoundRequest()
    {
        SendInterrupt(ScuInterruptSources.SoundRequestVector, ScuInterruptSources.SoundRequestLevel, ScuInterruptSources.SoundRequestMask, ScuInterruptSources.SoundRequestStatus);
        CheckInterruptDma(5);
    }

    public void SendSystemManager()
    {
        SendInterrupt(ScuInterruptSources.SystemManagerVector, ScuInterruptSources.SystemManagerLevel, ScuInterruptSources.SystemManagerMask, ScuInterruptSources.SystemManagerStatus);
    }

    public void SendPadInterrupt()
    {
        SendInterrupt(ScuInterruptSources.PadInterruptVector, ScuInterruptSources.PadInterruptLevel, ScuInterruptSources.PadInterruptMask, ScuInterruptSources.PadInterruptStatus);
    }

    public void SendLevel2DmaEnd()
    {
        SendInterrupt(ScuInterruptSources.Level2DmaEndVector, ScuInterruptSources.Level2DmaEndLevel, ScuInterruptSources.Level2DmaEndMask, ScuInterruptSources.Level2DmaEndStatus);
    }

    public void SendLevel1DmaEnd()
    {
        SendInterrupt(ScuInterruptSources.Level1DmaEndVector, ScuInterruptSources.Level1DmaEndLevel, ScuInterruptSources.Level1DmaEndMask, ScuInterruptSources.Level1DmaEndStatus);
    }

    public void SendLevel0DmaEnd()
    {
        SendInterrupt(ScuInterruptSources.Level0DmaEndVector, ScuInterruptSources.Level0DmaEndLevel, ScuInterruptSources.Level0DmaEndMask, ScuInterruptSources.Level0DmaEndStatus);
    }

    public void SendDmaIllegal()
    {
        SendInterrupt(ScuInterruptSources.DmaIllegalVector, ScuInterruptSources.DmaIllegalLevel, ScuInterruptSources.DmaIllegalMask, ScuInterruptSources.DmaIllegalStatus);
    }

    public void SendDrawEnd()
    {
        SendInterrupt(ScuInterruptSources.DrawEndVector, ScuInterruptSources.DrawEndLevel, ScuInterruptSources.DrawEndMask, ScuInterruptSources.DrawEndStatus);
        CheckInterruptDma(6);
    }

    private bool _cdInterruptAsserted;
    private bool _cdInterruptProhibited;
    public void SetCdInterruptLine(bool asserted)
    {
        _cdInterruptAsserted = asserted;
        if (CheckCdInterruptLine())
            TestInterruptMask();
    }

    private bool CheckCdInterruptLine()
    {
        if (!_cdInterruptAsserted || _cdInterruptProhibited)
            return false;
        _cdInterruptProhibited = true;
        _registers.IST |= 0x00010000;
        QueueInterrupt(0x50, 0x7, 0x8000, 0x00010000);
        return true;
    }

    public void SendExternalInterrupt00()
    {
        SendInterrupt(ScuInterruptSources.ExternalInterrupt00Vector, ScuInterruptSources.ExternalInterrupt00Level, ScuInterruptSources.ExternalInterrupt00Mask, ScuInterruptSources.ExternalInterrupt00Status);
    }

    public void SendExternalInterrupt01()
    {
        SendInterrupt(ScuInterruptSources.ExternalInterrupt01Vector, ScuInterruptSources.ExternalInterrupt01Level, ScuInterruptSources.ExternalInterrupt01Mask, ScuInterruptSources.ExternalInterrupt01Status);
    }

    public void SendExternalInterrupt02()
    {
        SendInterrupt(ScuInterruptSources.ExternalInterrupt02Vector, ScuInterruptSources.ExternalInterrupt02Level, ScuInterruptSources.ExternalInterrupt02Mask, ScuInterruptSources.ExternalInterrupt02Status);
    }

    public void SendExternalInterrupt03()
    {
        SendInterrupt(ScuInterruptSources.ExternalInterrupt03Vector, ScuInterruptSources.ExternalInterrupt03Level, ScuInterruptSources.ExternalInterrupt03Mask, ScuInterruptSources.ExternalInterrupt03Status);
    }

    public void SendExternalInterrupt04()
    {
        SendInterrupt(ScuInterruptSources.ExternalInterrupt04Vector, ScuInterruptSources.ExternalInterrupt04Level, ScuInterruptSources.ExternalInterrupt04Mask, ScuInterruptSources.ExternalInterrupt04Status);
    }

    public void SendExternalInterrupt05()
    {
        SendInterrupt(ScuInterruptSources.ExternalInterrupt05Vector, ScuInterruptSources.ExternalInterrupt05Level, ScuInterruptSources.ExternalInterrupt05Mask, ScuInterruptSources.ExternalInterrupt05Status);
    }

    public void SendExternalInterrupt06()
    {
        SendInterrupt(ScuInterruptSources.ExternalInterrupt06Vector, ScuInterruptSources.ExternalInterrupt06Level, ScuInterruptSources.ExternalInterrupt06Mask, ScuInterruptSources.ExternalInterrupt06Status);
    }

    public void SendExternalInterrupt07()
    {
        SendInterrupt(ScuInterruptSources.ExternalInterrupt07Vector, ScuInterruptSources.ExternalInterrupt07Level, ScuInterruptSources.ExternalInterrupt07Mask, ScuInterruptSources.ExternalInterrupt07Status);
    }

    public void SendExternalInterrupt08()
    {
        SendInterrupt(ScuInterruptSources.ExternalInterrupt08Vector, ScuInterruptSources.ExternalInterrupt08Level, ScuInterruptSources.ExternalInterrupt08Mask, ScuInterruptSources.ExternalInterrupt08Status);
    }

    public void SendExternalInterrupt09()
    {
        SendInterrupt(ScuInterruptSources.ExternalInterrupt09Vector, ScuInterruptSources.ExternalInterrupt09Level, ScuInterruptSources.ExternalInterrupt09Mask, ScuInterruptSources.ExternalInterrupt09Status);
    }

    public void SendExternalInterrupt10()
    {
        SendInterrupt(ScuInterruptSources.ExternalInterrupt10Vector, ScuInterruptSources.ExternalInterrupt10Level, ScuInterruptSources.ExternalInterrupt10Mask, ScuInterruptSources.ExternalInterrupt10Status);
    }

    public void SendExternalInterrupt11()
    {
        SendInterrupt(ScuInterruptSources.ExternalInterrupt11Vector, ScuInterruptSources.ExternalInterrupt11Level, ScuInterruptSources.ExternalInterrupt11Mask, ScuInterruptSources.ExternalInterrupt11Status);
    }

    public void SendExternalInterrupt12()
    {
        SendInterrupt(ScuInterruptSources.ExternalInterrupt12Vector, ScuInterruptSources.ExternalInterrupt12Level, ScuInterruptSources.ExternalInterrupt12Mask, ScuInterruptSources.ExternalInterrupt12Status);
    }

    public void SendExternalInterrupt13()
    {
        SendInterrupt(ScuInterruptSources.ExternalInterrupt13Vector, ScuInterruptSources.ExternalInterrupt13Level, ScuInterruptSources.ExternalInterrupt13Mask, ScuInterruptSources.ExternalInterrupt13Status);
    }

    public void SendExternalInterrupt14()
    {
        SendInterrupt(ScuInterruptSources.ExternalInterrupt14Vector, ScuInterruptSources.ExternalInterrupt14Level, ScuInterruptSources.ExternalInterrupt14Mask, ScuInterruptSources.ExternalInterrupt14Status);
    }

    public void SendExternalInterrupt15()
    {
        SendInterrupt(ScuInterruptSources.ExternalInterrupt15Vector, ScuInterruptSources.ExternalInterrupt15Level, ScuInterruptSources.ExternalInterrupt15Mask, ScuInterruptSources.ExternalInterrupt15Status);
    }

    private void RemoveAcknowledgedInterrupts()
    {
        uint kept = 0;
        for (uint i = 0; i < _registers.NumberOfInterrupts; i++)
        {
            var interrupt = _registers.Interrupts[i];
            if ((_registers.IST & interrupt.StatusBit) != 0)
                _registers.Interrupts[kept++] = interrupt;
        }

        Array.Clear(_registers.Interrupts, (int)kept, (int)(_registers.NumberOfInterrupts - kept));
        _registers.NumberOfInterrupts = kept;
    }
}
