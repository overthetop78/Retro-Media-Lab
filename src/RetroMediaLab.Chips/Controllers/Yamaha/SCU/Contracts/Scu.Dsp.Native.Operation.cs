namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private enum DspSlot
    {
        AC,
        P,
        ALU,
        Multiply,
        RX,
        RY,
        RA0,
        WA0,
        PC,
        TOP,
        LOP,
        Control,
        Jump,
        Delayed,
        CT0,
        CT1,
        CT2,
        CT3,
        Md,
        Hardware,
        Budget,
        Used,
        Reason,
        DmaInstruction,
        Count
    }

    private enum DspNativeOp
    {
        Constant,
        Copy,
        SignExtend32,
        ExtractBit,
        RotateLeft32,
        ReplaceBits,
        Add,
        Subtract,
        And,
        Or,
        Xor,
        Left,
        Right,
        Multiply,
        Equal,
        Less,
        ReadWord,
        WriteWord,
        Label,
        Jump,
        JumpZero,
        JumpNonzero
    }

    private readonly record struct DspNativeOperation(DspNativeOp Op, int Destination = 0, int Left = 0, int Right = 0, long Value = 0);
    private sealed record DspNativeTranslation(DspNativeOperation[] Operations, int Slots);
}
