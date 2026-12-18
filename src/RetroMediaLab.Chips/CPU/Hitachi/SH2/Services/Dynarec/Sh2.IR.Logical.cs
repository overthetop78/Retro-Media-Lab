using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using K = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed partial class Sh2NativeInstructionEmitter
{
    private bool TryEmitLogical()
    {
        switch (_kind)
        {
            case K.And: Register(Rn, Binary(J.IrOp.And, Register(Rn), Register(Rm))); break;
            case K.Or: Register(Rn, Or(Register(Rn), Register(Rm))); break;
            case K.Xor: Register(Rn, Xor(Register(Rn), Register(Rm))); break;
            case K.Not: Register(Rn, Not(Register(Rm))); break;
            case K.Andi: Register(0, And(Register(0), (byte)_opcode)); break;
            case K.Ori: Register(0, Or(Register(0), U((byte)_opcode))); break;
            case K.Xori: Register(0, Xor(Register(0), U((byte)_opcode))); break;
            case K.Tst: SetT(Equal(Binary(J.IrOp.And, Register(Rn), Register(Rm)), 0)); break;
            case K.Tsti: SetT(Equal(And(Register(0), (byte)_opcode), 0)); break;
            case K.Cmpeq: SetT(Binary(J.IrOp.Equal, Register(Rn), Register(Rm))); break;
            case K.Cmpim: SetT(Equal(Register(0), unchecked((uint)(sbyte)_opcode))); break;
            case K.Cmpgt: SetT(Binary(J.IrOp.LessSigned, Register(Rm), Register(Rn))); break;
            case K.Cmphi: SetT(Binary(J.IrOp.LessUnsigned, Register(Rm), Register(Rn))); break;
            case K.Cmpge: SetT(Equal(Binary(J.IrOp.LessSigned, Register(Rn), Register(Rm)), 0)); break;
            case K.Cmphs: SetT(Equal(Binary(J.IrOp.LessUnsigned, Register(Rn), Register(Rm)), 0)); break;
            case K.Cmppl: SetT(Binary(J.IrOp.LessSigned, U(0), Register(Rn))); break;
            case K.Cmppz: SetT(Equal(Binary(J.IrOp.LessSigned, Register(Rn), U(0)), 0)); break;
            case K.Cmpstr:
            {
                J.Value different = Xor(Register(Rn), Register(Rm));
                J.Value anyEqual = Equal(And(different, byte.MaxValue), 0);
                for (uint shift = 8; shift < 32; shift += 8)
                    anyEqual = Or(anyEqual, Equal(And(Shr(different, shift), byte.MaxValue), 0));
                SetT(anyEqual);
                break;
            }
            case K.Extub: Register(Rn, And(Register(Rm), byte.MaxValue)); break;
            case K.Extuw: Register(Rn, And(Register(Rm), ushort.MaxValue)); break;
            case K.Extsb:
                Register(Rn, Binary(J.IrOp.ShiftArithmetic, Shl(Register(Rm), 24), U(24)));
                break;
            case K.Extsw: Register(Rn, SignedWord(Register(Rm))); break;
            case K.Swapb:
            {
                J.Value source = Register(Rm);
                Register(Rn, Or(And(source, ~((uint)ushort.MaxValue)),
                    Or(Shl(And(source, byte.MaxValue), 8), And(Shr(source, 8), byte.MaxValue))));
                break;
            }
            case K.Swapw:
            {
                J.Value source = Register(Rm);
                Register(Rn, Or(Shl(source, 16), Shr(source, 16)));
                break;
            }
            case K.Xtrct:
                Register(Rn, Or(Shl(Register(Rm), 16), Shr(Register(Rn), 16)));
                break;
            default:
                return TryEmitSingleRegisterShift();
        }
        Sequential();
        return true;
    }

    private bool TryEmitSingleRegisterShift()
    {
        switch (_kind)
        {
            case K.Shll:
            case K.Shal:
            {
                J.Value source = Register(Rn);
                SetT(Shr(source, 31));
                Register(Rn, Shl(source, 1));
                break;
            }
            case K.Shlr:
            case K.Shar:
            {
                J.Value source = Register(Rn);
                SetT(And(source, 1));
                Register(Rn, _kind == K.Shar
                    ? Binary(J.IrOp.ShiftArithmetic, source, U(1)) : Shr(source, 1));
                break;
            }
            case K.Shll2: Register(Rn, Shl(Register(Rn), 2)); break;
            case K.Shll8: Register(Rn, Shl(Register(Rn), 8)); break;
            case K.Shll16: Register(Rn, Shl(Register(Rn), 16)); break;
            case K.Shlr2: Register(Rn, Shr(Register(Rn), 2)); break;
            case K.Shlr8: Register(Rn, Shr(Register(Rn), 8)); break;
            case K.Shlr16: Register(Rn, Shr(Register(Rn), 16)); break;
            case K.Rotl:
            case K.Rotr:
            case K.Rotcl:
            case K.Rotcr:
            {
                bool left = _kind is K.Rotl or K.Rotcl;
                bool throughCarry = _kind is K.Rotcl or K.Rotcr;
                J.Value source = Register(Rn);
                J.Value shiftedOut = left ? Shr(source, 31) : And(source, 1);
                J.Value shiftedIn = throughCarry ? T : shiftedOut;
                J.Value result = left ? Or(Shl(source, 1), shiftedIn)
                    : Or(Shr(source, 1), Shl(shiftedIn, 31));
                Register(Rn, result);
                SetT(shiftedOut);
                break;
            }
            default: return false;
        }
        Sequential();
        return true;
    }
}
