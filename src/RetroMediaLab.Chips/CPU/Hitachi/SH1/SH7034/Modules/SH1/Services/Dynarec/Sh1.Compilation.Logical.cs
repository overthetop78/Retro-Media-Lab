using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Enums.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.SH1;

internal sealed partial class Sh1NativeInstructionEmitter
{
    private bool TryEmitLogical()
    {
        switch (_kind)
        {
            case InstructionKind.And: Register(Rn, Binary(Dynarec.IrOp.And, Register(Rn), Register(Rm))); break;
            case InstructionKind.Or: Register(Rn, Or(Register(Rn), Register(Rm))); break;
            case InstructionKind.Xor: Register(Rn, Xor(Register(Rn), Register(Rm))); break;
            case InstructionKind.Not: Register(Rn, Not(Register(Rm))); break;
            case InstructionKind.Andi: Register(0, And(Register(0), (byte)_opcode)); break;
            case InstructionKind.Ori: Register(0, Or(Register(0), U((byte)_opcode))); break;
            case InstructionKind.Xori: Register(0, Xor(Register(0), U((byte)_opcode))); break;
            case InstructionKind.Tst: SetT(Equal(Binary(Dynarec.IrOp.And, Register(Rn), Register(Rm)), 0)); break;
            case InstructionKind.Tsti: SetT(Equal(And(Register(0), (byte)_opcode), 0)); break;
            case InstructionKind.Cmpeq: SetT(Binary(Dynarec.IrOp.Equal, Register(Rn), Register(Rm))); break;
            case InstructionKind.Cmpim: SetT(Equal(Register(0), unchecked((uint)(sbyte)_opcode))); break;
            case InstructionKind.Cmpgt: SetT(Binary(Dynarec.IrOp.LessSigned, Register(Rm), Register(Rn))); break;
            case InstructionKind.Cmphi: SetT(Binary(Dynarec.IrOp.LessUnsigned, Register(Rm), Register(Rn))); break;
            case InstructionKind.Cmpge: SetT(Equal(Binary(Dynarec.IrOp.LessSigned, Register(Rn), Register(Rm)), 0)); break;
            case InstructionKind.Cmphs: SetT(Equal(Binary(Dynarec.IrOp.LessUnsigned, Register(Rn), Register(Rm)), 0)); break;
            case InstructionKind.Cmppl: SetT(Binary(Dynarec.IrOp.LessSigned, U(0), Register(Rn))); break;
            case InstructionKind.Cmppz: SetT(Equal(Binary(Dynarec.IrOp.LessSigned, Register(Rn), U(0)), 0)); break;
            case InstructionKind.Cmpstr:
            {
                Dynarec.Value different = Xor(Register(Rn), Register(Rm));
                Dynarec.Value anyEqual = Equal(And(different, byte.MaxValue), 0);
                for (uint shift = 8; shift < 32; shift += 8)
                    anyEqual = Or(anyEqual, Equal(And(Shr(different, shift), byte.MaxValue), 0));
                SetT(anyEqual);
                break;
            }
            case InstructionKind.Extub: Register(Rn, And(Register(Rm), byte.MaxValue)); break;
            case InstructionKind.Extuw: Register(Rn, And(Register(Rm), ushort.MaxValue)); break;
            case InstructionKind.Extsb:
                Register(Rn, Binary(Dynarec.IrOp.ShiftArithmetic, Shl(Register(Rm), 24), U(24)));
                break;
            case InstructionKind.Extsw: Register(Rn, SignedWord(Register(Rm))); break;
            case InstructionKind.Swapb:
            {
                Dynarec.Value source = Register(Rm);
                Register(Rn, Or(And(source, ~((uint)ushort.MaxValue)),
                    Or(Shl(And(source, byte.MaxValue), 8), And(Shr(source, 8), byte.MaxValue))));
                break;
            }
            case InstructionKind.Swapw:
            {
                Dynarec.Value source = Register(Rm);
                Register(Rn, Or(Shl(source, 16), Shr(source, 16)));
                break;
            }
            case InstructionKind.Xtrct:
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
            case InstructionKind.Shll:
            case InstructionKind.Shal:
            {
                Dynarec.Value source = Register(Rn);
                SetT(Shr(source, 31));
                Register(Rn, Shl(source, 1));
                break;
            }
            case InstructionKind.Shlr:
            case InstructionKind.Shar:
            {
                Dynarec.Value source = Register(Rn);
                SetT(And(source, 1));
                Register(Rn, _kind == InstructionKind.Shar
                    ? Binary(Dynarec.IrOp.ShiftArithmetic, source, U(1)) : Shr(source, 1));
                break;
            }
            case InstructionKind.Shll2: Register(Rn, Shl(Register(Rn), 2)); break;
            case InstructionKind.Shll8: Register(Rn, Shl(Register(Rn), 8)); break;
            case InstructionKind.Shll16: Register(Rn, Shl(Register(Rn), 16)); break;
            case InstructionKind.Shlr2: Register(Rn, Shr(Register(Rn), 2)); break;
            case InstructionKind.Shlr8: Register(Rn, Shr(Register(Rn), 8)); break;
            case InstructionKind.Shlr16: Register(Rn, Shr(Register(Rn), 16)); break;
            case InstructionKind.Rotl:
            case InstructionKind.Rotr:
            case InstructionKind.Rotcl:
            case InstructionKind.Rotcr:
            {
                bool left = _kind is InstructionKind.Rotl or InstructionKind.Rotcl;
                bool throughCarry = _kind is InstructionKind.Rotcl or InstructionKind.Rotcr;
                Dynarec.Value source = Register(Rn);
                Dynarec.Value shiftedOut = left ? Shr(source, 31) : And(source, 1);
                Dynarec.Value shiftedIn = throughCarry ? T : shiftedOut;
                Dynarec.Value result = left ? Or(Shl(source, 1), shiftedIn)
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
