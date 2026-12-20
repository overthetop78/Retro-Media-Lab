using RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Constants;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Contracts;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Enums;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services;

internal static class Z80DecodeTable
{
    private static readonly Z80DecodedInstruction[] Instructions = Create();

    internal static ref readonly Z80DecodedInstruction Decode(byte opcode) => ref Instructions[opcode];

    private static Z80DecodedInstruction[] Create()
    {
        var table = new Z80DecodedInstruction[Z80DecodeConstants.OpcodeCount];
        for (int opcode = 0; opcode < table.Length; opcode++)
            table[opcode] = new(Classify(opcode),
                (byte)(opcode >> Z80DecodeConstants.GroupShift),
                (byte)((opcode >> Z80DecodeConstants.RegisterShift) & Z80DecodeConstants.RegisterMask),
                (byte)(opcode & Z80DecodeConstants.RegisterMask),
                (byte)((opcode >> Z80DecodeConstants.PairShift) & Z80DecodeConstants.PairMask),
                (byte)(opcode & Z80DecodeConstants.RestartMask));
        return table;
    }

    private static Z80InstructionFamily Classify(int opcode)
    {
        if ((opcode & Z80DecodeConstants.GroupMask) == Z80DecodeConstants.LoadGroup)
            return Z80InstructionFamily.LoadRegister;
        if ((opcode & Z80DecodeConstants.GroupMask) == Z80DecodeConstants.ArithmeticGroup)
            return Z80InstructionFamily.ArithmeticRegister;
        Z80InstructionFamily pair = (opcode & Z80DecodeConstants.PairPatternMask) switch
        {
            0x01 => Z80InstructionFamily.LoadPairImmediate,
            0x03 => Z80InstructionFamily.IncrementPair,
            0x0B => Z80InstructionFamily.DecrementPair,
            0x09 => Z80InstructionFamily.AddPair,
            0xC1 => Z80InstructionFamily.PopPair,
            0xC5 => Z80InstructionFamily.PushPair,
            _ => Z80InstructionFamily.Special
        };
        if (pair != Z80InstructionFamily.Special) return pair;
        if ((opcode & Z80DecodeConstants.IncrementPatternMask) == 0x04)
            return Z80InstructionFamily.IncrementDecrementByte;
        return (opcode & Z80DecodeConstants.RegisterPatternMask) switch
        {
            0x06 => Z80InstructionFamily.LoadByteImmediate,
            0xC0 => Z80InstructionFamily.ReturnConditional,
            0xC2 => Z80InstructionFamily.JumpConditional,
            0xC4 => Z80InstructionFamily.CallConditional,
            0xC6 => Z80InstructionFamily.ArithmeticImmediate,
            0xC7 => Z80InstructionFamily.Restart,
            _ => Z80InstructionFamily.Special
        };
    }
}
