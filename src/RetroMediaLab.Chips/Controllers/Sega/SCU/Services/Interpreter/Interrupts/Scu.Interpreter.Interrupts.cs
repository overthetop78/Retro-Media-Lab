using RetroMediaLab.Chips.CPU.Hitachi.SH2;
#if OPTIMIZED_DMA
using System.Buffers.Binary;
using System.Runtime.InteropServices;
#endif

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;

public sealed partial class ScuInterpreter
{
    private void TestInterruptMask()
    {
        for (uint i = 0; i < _registers.NumberOfInterrupts; i++)
        {
            uint index = _registers.NumberOfInterrupts - 1 - i;
            Interrupt interrupt = _registers.Interrupts[index];
            if ((_registers.IMS & interrupt.Mask) == 0)
            {
                _sendMasterInterrupt(interrupt.Vector, interrupt.Level);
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

        _registers.Interrupts[_registers.NumberOfInterrupts] = new Interrupt(vector, level, mask, statusBit);
        _registers.NumberOfInterrupts++;

        for (uint i = 0; i < _registers.NumberOfInterrupts - 1; i++)
        {
            for (uint j = i + 1; j < _registers.NumberOfInterrupts; j++)
            {
                if (_registers.Interrupts[i].Level > _registers.Interrupts[j].Level)
                {
                    Interrupt item = _registers.Interrupts[i];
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
            _sendMasterInterrupt(vector, level);
        }
        else
        {
            QueueInterrupt(vector, level, mask, statusBit);
            _registers.IST |= statusBit;
        }
    }

    private void CheckInterruptDma(uint id)
    {
        if ((_registers.D0EN & 0x100) != 0 && (_registers.D0MD & 7) == id)
        {
            ScuDma(new DmaInfo
            {
                Mode = 0,
                ReadAddress = _registers.D0R,
                WriteAddress = _registers.D0W,
                TransferNumber = _registers.D0C,
                AddValue = _registers.D0AD,
                ModeAddressUpdate = _registers.D0MD,
            });
            _registers.D0EN = 0;
        }
        if ((_registers.D1EN & 0x100) != 0 && (_registers.D1MD & 7) == id)
        {
            ScuDma(new DmaInfo
            {
                Mode = 1,
                ReadAddress = _registers.D1R,
                WriteAddress = _registers.D1W,
                TransferNumber = _registers.D1C,
                AddValue = _registers.D1AD,
                ModeAddressUpdate = _registers.D1MD,
            });
            _registers.D1EN = 0;
        }
        if ((_registers.D2EN & 0x100) != 0 && (_registers.D2MD & 7) == id)
        {
            ScuDma(new DmaInfo
            {
                Mode = 2,
                ReadAddress = _registers.D2R,
                WriteAddress = _registers.D2W,
                TransferNumber = _registers.D2C,
                AddValue = _registers.D0AD,
                ModeAddressUpdate = _registers.D2MD,
            });
            _registers.D2EN = 0;
        }
    }

    public void SendVBlankIn()

  {
        SendInterrupt(0x40, 0xF, 0x0001, 0x0001);
        CheckInterruptDma(0);
    }

    public void SendVBlankOut()
    {
        SendInterrupt(0x41, 0xE, 0x0002, 0x0002);
        _registers.Timer0 = 0;
        if ((_registers.T1MD & 1) != 0 && _registers.Timer0 == _registers.T0C)
            SendTimer0();
        CheckInterruptDma(1);
    }

    public void SendHBlankIn()
    {
        SendInterrupt(0x42, 0xD, 0x0004, 0x0004);
        _registers.Timer0++;
        if ((_registers.T1MD & 1) != 0 && _registers.Timer0 == _registers.T0C)
            SendTimer0();
        CheckInterruptDma(2);
    }

    public void SendTimer0()

  {
        SendInterrupt(0x43, 0xC, 0x0008, 0x00000008);
        CheckInterruptDma(3);
    }

    public void SendTimer1()

  {
        SendInterrupt(0x44, 0xB, 0x0010, 0x00000010);
        CheckInterruptDma(4);
    }

    public void SendDspEnd()
    {
        SendInterrupt(0x45, 0xA, 0x0020, 0x00000020);
    }

    public void SendSoundRequest()
    {
        SendInterrupt(0x46, 0x9, 0x0040, 0x00000040);
        CheckInterruptDma(5);
    }

    public void SendSystemManager()

  {
        SendInterrupt(0x47, 0x8, 0x0080, 0x00000080);
    }

    public void SendPadInterrupt()

  {
        SendInterrupt(0x48, 0x8, 0x0100, 0x00000100);
    }

    public void SendLevel2DmaEnd()

  {
        SendInterrupt(0x49, 0x6, 0x0200, 0x00000200);
    }

    public void SendLevel1DmaEnd()

  {
        SendInterrupt(0x4A, 0x6, 0x0400, 0x00000400);
    }

    public void SendLevel0DmaEnd()

  {
        SendInterrupt(0x4B, 0x5, 0x0800, 0x00000800);
    }

    public void SendDmaIllegal()

  {
        SendInterrupt(0x4C, 0x3, 0x1000, 0x00001000);
    }

    public void SendDrawEnd()

  {
        SendInterrupt(0x4D, 0x2, 0x2000, 0x00002000);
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
        SendInterrupt(0x50, 0x7, 0x8000, 0x00010000);
    }

    public void SendExternalInterrupt01()

  {
        SendInterrupt(0x51, 0x7, 0x8000, 0x00020000);
    }

    public void SendExternalInterrupt02()

  {
        SendInterrupt(0x52, 0x7, 0x8000, 0x00040000);
    }

    public void SendExternalInterrupt03()

  {
        SendInterrupt(0x53, 0x7, 0x8000, 0x00080000);
    }

    public void SendExternalInterrupt04()

  {
        SendInterrupt(0x54, 0x4, 0x8000, 0x00100000);
    }

    public void SendExternalInterrupt05()

  {
        SendInterrupt(0x55, 0x4, 0x8000, 0x00200000);
    }

    public void SendExternalInterrupt06()

  {
        SendInterrupt(0x56, 0x4, 0x8000, 0x00400000);
    }

    public void SendExternalInterrupt07()

  {
        SendInterrupt(0x57, 0x4, 0x8000, 0x00800000);
    }

    public void SendExternalInterrupt08()

  {
        SendInterrupt(0x58, 0x1, 0x8000, 0x01000000);
    }

    public void SendExternalInterrupt09()

  {
        SendInterrupt(0x59, 0x1, 0x8000, 0x02000000);
    }

    public void SendExternalInterrupt10()

  {
        SendInterrupt(0x5A, 0x1, 0x8000, 0x04000000);
    }

    public void SendExternalInterrupt11()

  {
        SendInterrupt(0x5B, 0x1, 0x8000, 0x08000000);
    }

    public void SendExternalInterrupt12()

  {
        SendInterrupt(0x5C, 0x1, 0x8000, 0x10000000);
    }

    public void SendExternalInterrupt13()

  {
        SendInterrupt(0x5D, 0x1, 0x8000, 0x20000000);
    }

    public void SendExternalInterrupt14()

  {
        SendInterrupt(0x5E, 0x1, 0x8000, 0x40000000);
    }

    public void SendExternalInterrupt15()

  {
        SendInterrupt(0x5F, 0x1, 0x8000, 0x80000000);
    }
}
