namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Enums;

internal enum Z80InstructionFamily : byte
{
    Special, LoadPairImmediate, IncrementPair, DecrementPair, AddPair,
    IncrementDecrementByte, LoadByteImmediate, LoadRegister, ArithmeticRegister,
    ReturnConditional, PopPair, JumpConditional, CallConditional, PushPair,
    ArithmeticImmediate, Restart
}
