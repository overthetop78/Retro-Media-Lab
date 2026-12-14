using System.Diagnostics;

namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    private void ControllerTestEnd()
    {
        Debug.Assert(_state == R6785OperatingState.ControllerTest);
        _state = R6785OperatingState.DspTest;
        ScheduleCallback(SelfTestDelayMilliseconds);
    }

    private void ControllerTestStart()
    {
        Debug.Assert(_state == R6785OperatingState.Resetting);
        _state = R6785OperatingState.ControllerTest;
        Registers.TDBE = 1;
        SetReg16(0x1d, 0x1c, 0xea3c);
        SetReg16(0x1b, 0x1a, 0x5536);
        SetReg16(0x19, 0x18, 0x5f4c);
        SetReg16(0x17, 0x16, 0x3835);
        SetReg16(0x15, 0x14, 0x0801);
        SetReg16(0x13, 0x12, 0x3730);
        SetReg16(0x11, 0x00, 0x4241);
        ControllerTestEnd();
    }

    private void SetReg16(int high, int low, ushort value)
    {
        Registers.Data[high] = (byte)(value >> 8);
        Registers.Data[low] = unchecked((byte)(value & 0xff));
    }
}
