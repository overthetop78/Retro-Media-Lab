using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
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
        ClearDspBlocks();
        InvalidateDspProgram();
        Array.Clear(_dmaQueue);
        _timer1Running = false;
        _timer1CycleRemainder = 0;
        _dspHardware.PC = 0;
        _dspHardware.JumpAddress = uint.MaxValue;
        _dspHardware.JumpDelayed = 0;
        _dspClockRemainder = 0;
        Array.Clear(_incrementFlags);
        _cdInterruptAsserted = false;
        _cdInterruptProhibited = false;
        _registers.D0AD = _registers.D1AD = _registers.D2AD = 0x101;
        _registers.D0EN = _registers.D1EN = _registers.D2EN = 0;
        _registers.D0MD = _registers.D1MD = _registers.D2MD = 7;
        _registers.DSTP = 0;
        _registers.DSTA = 0;
        _dspHardware.ProgControlPort.All = 0;
        _registers.PDA = 0;
        _registers.T1MD = 0;
        _registers.IMS = 0xBFFF;
        _registers.IST = 0;
        _registers.AIACK = 0;
        _registers.ASR0 = _registers.ASR1 = 0;
        _registers.AREF = 0;
        _registers.RSEL = 0;
        _registers.VER = ReportedVersion;
        _registers.Timer0 = 0;
        _registers.Timer1 = 0;
        Array.Clear(_registers.Interrupts);
        _registers.NumberOfInterrupts = 0;
    }
}
