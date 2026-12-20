namespace RetroMediaLab.Chips.IO.VLSI.VL86C410.Enums;

public enum Vl86C410Register : uint
{
    Control = 0x00,
    Keyboard = 0x04,
    IrqStatusA = 0x10,
    IrqRequestA = 0x14,
    IrqMaskA = 0x18,
    IrqStatusB = 0x20,
    IrqRequestB = 0x24,
    IrqMaskB = 0x28,
    FiqStatus = 0x30,
    FiqRequest = 0x34,
    FiqMask = 0x38,
    TimerBase = 0x40
}
