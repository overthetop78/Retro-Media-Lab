using C = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809Constants;
using N = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

public sealed partial class Cpu6809
{
    private sealed partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private J.Value IsNonZero(J.Value value)
                => Binary(J.IrOp.LessUnsigned, Const(0), value);
            private J.Value SetFlag(J.Value cc, byte flag, J.Value condition)
                => Cpu6809Ir.Flag(_b, cc, flag, condition);

            private int UnaryInstruction(byte opcode, J.Value address)
            {
                int operation = opcode & C.NibbleMask;
                bool accumulator = opcode is >= 0x40 and <= 0x5f;
                if (operation == 1) operation = 0;
                if (operation == 5) operation = 4;
                if (operation == 0x0e && !accumulator)
                {
                    Store(N.Word.Pc, address);
                    return opcode >= 0x70 ? 4 : 3;
                }
                N.Word target = opcode < 0x50 ? N.Word.A : N.Word.B;
                J.Value value = accumulator ? Load(target) : Read(address);
                J.Value cc = Load(N.Word.Cc);
                J.Value result;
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
                        J.Value oldCarry = IsNonZero(And(cc, C.Carry));
                        Cpu6809Ir.Result complement = Cpu6809Ir.Load(_b,
                            Byte(_b.Unary(J.IrOp.Not, value, J.IrType.I32)), cc, false);
                        Cpu6809Ir.Result negated = Cpu6809Ir.SubtractByte(_b, Const(0), value, Const(0), cc);
                        result = _b.Choose(oldCarry, complement.Value, negated.Value);
                        cc = _b.Choose(oldCarry,
                            SetFlag(complement.ConditionCode, C.Carry, Const(1)), negated.ConditionCode);
                        break;
                    }
                    case 3:
                        result = Byte(_b.Unary(J.IrOp.Not, value, J.IrType.I32));
                        cc = Cpu6809Ir.Nz(_b, cc, result, false);
                        cc = SetFlag(SetFlag(cc, C.Overflow, Const(0)), C.Carry, Const(1));
                        break;
                    case 4:
                        result = ShiftRight(value, 1);
                        cc = SetFlag(cc, C.Carry, IsNonZero(And(value, 1)));
                        cc = Cpu6809Ir.Nz(_b, cc, result, false);
                        break;
                    case 6:
                    {
                        J.Value carry = _b.Choose(IsNonZero(And(cc, C.Carry)), Const(C.ByteSign), Const(0));
                        result = Or(ShiftRight(value, 1), carry);
                        cc = SetFlag(cc, C.Carry, IsNonZero(And(value, 1)));
                        cc = Cpu6809Ir.Nz(_b, cc, result, false);
                        break;
                    }
                    case 7:
                        result = Byte(Binary(J.IrOp.ShiftArithmetic, SignedByte(value), Const(1)));
                        cc = SetFlag(cc, C.Carry, IsNonZero(And(value, 1)));
                        cc = Cpu6809Ir.Nz(_b, cc, result, false);
                        break;
                    case 8:
                    case 9:
                    {
                        J.Value low = operation == 9 ? IsNonZero(And(cc, C.Carry)) : Const(0);
                        result = Byte(Or(ShiftLeft(value, 1), low));
                        cc = Cpu6809Ir.Nz(_b, cc, result, false);
                        cc = SetFlag(cc, C.Carry, IsNonZero(And(value, C.ByteSign)));
                        cc = SetFlag(cc, C.Overflow, IsNonZero(And(Xor(value, result), C.ByteSign)));
                        break;
                    }
                    case 0x0a:
                    case 0x0b:
                        result = Byte(Sub(value, Const(1)));
                        cc = Cpu6809Ir.Nz(_b, cc, result, false);
                        cc = SetFlag(cc, C.Overflow, Equal(value, Const(C.ByteSign)));
                        if (operation == 0x0b) cc = SetFlag(cc, C.Carry, IsNonZero(value));
                        break;
                    case 0x0c:
                        result = Byte(Add(value, Const(1)));
                        cc = Cpu6809Ir.Nz(_b, cc, result, false);
                        cc = SetFlag(cc, C.Overflow, Equal(value, Const(C.ByteSign - 1)));
                        break;
                    case 0x0d:
                        Read(Load(N.Word.Pc));
                        LoadFlags(value, false);
                        return accumulator ? 2 : opcode >= 0x70 ? 7 : 6;
                    case 0x0e:
                    case 0x0f:
                    {
                        Cpu6809Ir.Result cleared = Cpu6809Ir.Load(_b, Const(0), cc, false);
                        result = cleared.Value;
                        cc = cleared.ConditionCode;
                        if (operation == 0x0f) cc = SetFlag(cc, C.Carry, Const(0));
                        break;
                    }
                    default:
                        throw Illegal(opcode);
                }
                Store(N.Word.Cc, cc);
                Read(Load(N.Word.Pc));
                if (accumulator) Store(target, result);
                else Write(address, result);
                return accumulator ? 2 : opcode >= 0x70 ? 7 : 6;
            }
        }
    }
}
