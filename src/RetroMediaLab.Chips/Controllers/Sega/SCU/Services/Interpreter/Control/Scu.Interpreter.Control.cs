using RetroMediaLab.Chips.CPU.Hitachi.SH2;
#if OPTIMIZED_DMA
using System.Buffers.Binary;
using System.Runtime.InteropServices;
#endif

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;

public sealed partial class ScuInterpreter
{
    public void SetupQuickLoad()
    {
        _registers.D1AD = _registers.D2AD = 0;
        _registers.D0EN = 0x101;
        _registers.IST = 0x2006;
        _registers.AIACK = 1;
        _registers.ASR0 = _registers.ASR1 = 0x1FF01FF0;
        _registers.AREF = 0x1F;
        _registers.RSEL = 1;
    }

    public void Reset()
    {
        _cdInterruptAsserted = false;
        _cdInterruptProhibited = false;

        _registers.D0AD = _registers.D1AD = _registers.D2AD = 0x101;
        _registers.D0EN = _registers.D1EN = _registers.D2EN = 0;
        _registers.D0MD = _registers.D1MD = _registers.D2MD = 7;
        _registers.DSTP = 0;
        _registers.DSTA = 0;
        _dsp.ProgControlPort.All = 0;
        _registers.PDA = 0;
        _registers.T1MD = 0;
        _registers.IMS = 0xBFFF;
        _registers.IST = 0;
        _registers.AIACK = 0;
        _registers.ASR0 = _registers.ASR1 = 0;
        _registers.AREF = 0;
        _registers.RSEL = 0;
        _registers.VER = 4;
        _registers.Timer0 = 0;
        _registers.Timer1 = 0;

        Array.Clear(_registers.Interrupts);
        _registers.NumberOfInterrupts = 0;
    }

}
