using System.Diagnostics;

namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    private void DspTestStart()
    {
        Debug.Assert(_state == R6785OperatingState.DspTest);
        _state = R6785OperatingState.EndDsp;
        Debug.WriteLine(DspTestStartMessage23);
        Registers.TDBE = 1;
        SetReg16(0x1b, 0x1a, 0xf083);
        SetReg16(0x19, 0x18, 0x46ee);
        SetReg16(0x17, 0x16, 0x00fa);
        SetReg16(0x15, 0x14, 0x0a09);
        SetReg16(0x13, 0x12, 0x3730);
        SetReg16(0x11, 0x00, 0x2041);
        ScheduleCallback(SelfTestDelayMilliseconds);
    }

    private void DspTestEnd()
    {
        Debug.Assert(_state == R6785OperatingState.EndDsp);
        _state = R6785OperatingState.Normal;
        Debug.WriteLine(DspTestEndMessage24);
        NormalDefaultRegs();
    }
}
