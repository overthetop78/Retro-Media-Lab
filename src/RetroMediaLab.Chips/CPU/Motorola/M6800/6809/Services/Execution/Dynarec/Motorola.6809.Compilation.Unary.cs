using Cpu6809Constants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809Constants;
using Cpu6809NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

public sealed partial class Cpu6809
{
    private sealed partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private Dynarec.Value IsNonZero(Dynarec.Value value)
                => Binary(Dynarec.IrOp.LessUnsigned, Const(0), value);
            private Dynarec.Value SetFlag(Dynarec.Value cc, byte flag, Dynarec.Value condition)
                => Cpu6809Ir.Flag(_b, cc, flag, condition);

            private int UnaryInstruction(byte opcode, Dynarec.Value address)
            {
                int operation = opcode & Cpu6809Constants.NibbleMask;
                bool accumulator = opcode is >= 0x40 and <= 0x5f;
                if (operation == 1) operation = 0;
                if (operation == 5) operation = 4;
                if (operation == 0x0e && !accumulator)
                {
                    Store(Cpu6809NativeConstants.Word.Pc, address);
                    return opcode >= 0x70 ? 4 : 3;
                }
                Cpu6809NativeConstants.Word target = opcode < 0x50 ? Cpu6809NativeConstants.Word.A : Cpu6809NativeConstants.Word.B;
                Dynarec.Value value = accumulator ? Load(target) : Read(address);
                Dynarec.Value cc = Load(Cpu6809NativeConstants.Word.Cc);
                Dynarec.Value result;
                switch (operation)
                {
                    case 0:
                    {
                        Cpu6809Ir.Result negated = Cpu6809Ir.SubtractByte(_b, Const(0), value, Const(0), cc);
                        result = negated.Value;
                        cc = negated.ConditionCode;
                        break;
                    }
                    case 2:
                    {
                        Dynarec.Value oldCarry = IsNonZero(And(cc, Cpu6809Constants.Carry));
                        Cpu6809Ir.Result complement = Cpu6809Ir.Load(_b,
                            Byte(Unary(Dynarec.IrOp.Not, value, Dynarec.DataType.I32)), cc, false);
                        Cpu6809Ir.Result negated = Cpu6809Ir.SubtractByte(_b, Const(0), value, Const(0), cc);
                        result = Choose(oldCarry, complement.Value, negated.Value);
                        cc = Choose(oldCarry,
                            SetFlag(complement.ConditionCode, Cpu6809Constants.Carry, Const(1)), negated.ConditionCode);
                        break;
                    }
                    case 3:
                        result = Byte(Unary(Dynarec.IrOp.Not, value, Dynarec.DataType.I32));
                        cc = Cpu6809Ir.Nz(_b, cc, result, false);
                        cc = SetFlag(SetFlag(cc, Cpu6809Constants.Overflow, Const(0)), Cpu6809Constants.Carry, Const(1));
                        break;
                    case 4:
                        result = ShiftRight(value, 1);
                        cc = SetFlag(cc, Cpu6809Constants.Carry, IsNonZero(And(value, 1)));
                        cc = Cpu6809Ir.Nz(_b, cc, result, false);
                        break;
                    case 6:
                    {
                        Dynarec.Value carry = Choose(IsNonZero(And(cc, Cpu6809Constants.Carry)), Const(Cpu6809Constants.ByteSign), Const(0));
                        result = Or(ShiftRight(value, 1), carry);
                        cc = SetFlag(cc, Cpu6809Constants.Carry, IsNonZero(And(value, 1)));
                        cc = Cpu6809Ir.Nz(_b, cc, result, false);
                        break;
                    }
                    case 7:
                        result = Byte(Binary(Dynarec.IrOp.ShiftArithmetic, SignedByte(value), Const(1)));
                        cc = SetFlag(cc, Cpu6809Constants.Carry, IsNonZero(And(value, 1)));
                        cc = Cpu6809Ir.Nz(_b, cc, result, false);
                        break;
                    case 8:
                    case 9:
                    {
                        Dynarec.Value low = operation == 9 ? IsNonZero(And(cc, Cpu6809Constants.Carry)) : Const(0);
                        result = Byte(Or(ShiftLeft(value, 1), low));
                        cc = Cpu6809Ir.Nz(_b, cc, result, false);
                        cc = SetFlag(cc, Cpu6809Constants.Carry, IsNonZero(And(value, Cpu6809Constants.ByteSign)));
                        cc = SetFlag(cc, Cpu6809Constants.Overflow, IsNonZero(And(Xor(value, result), Cpu6809Constants.ByteSign)));
                        break;
                    }
                    case 0x0a:
                    case 0x0b:
                        result = Byte(Sub(value, Const(1)));
                        cc = Cpu6809Ir.Nz(_b, cc, result, false);
                        cc = SetFlag(cc, Cpu6809Constants.Overflow, Equal(value, Const(Cpu6809Constants.ByteSign)));
                        if (operation == 0x0b) cc = SetFlag(cc, Cpu6809Constants.Carry, IsNonZero(value));
                        break;
                    case 0x0c:
                        result = Byte(Add(value, Const(1)));
                        cc = Cpu6809Ir.Nz(_b, cc, result, false);
                        cc = SetFlag(cc, Cpu6809Constants.Overflow, Equal(value, Const(Cpu6809Constants.ByteSign - 1)));
                        break;
                    case 0x0d:
                        Read(Load(Cpu6809NativeConstants.Word.Pc));
                        LoadFlags(value, false);
                        return accumulator ? 2 : opcode >= 0x70 ? 7 : 6;
                    case 0x0e:
                    case 0x0f:
                    {
                        Cpu6809Ir.Result cleared = Cpu6809Ir.Load(_b, Const(0), cc, false);
                        result = cleared.Value;
                        cc = cleared.ConditionCode;
                        if (operation == 0x0f) cc = SetFlag(cc, Cpu6809Constants.Carry, Const(0));
                        break;
                    }
                    default:
                        throw Illegal(opcode);
                }
                Store(Cpu6809NativeConstants.Word.Cc, cc);
                Read(Load(Cpu6809NativeConstants.Word.Pc));
                if (accumulator) Store(target, result);
                else Write(address, result);
                return accumulator ? 2 : opcode >= 0x70 ? 7 : 6;
            }
        }
    }
}
