using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2JitConstants;
using K = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed partial class Sh2NativeInstructionEmitter
{
    private J.Value SignedWord(J.Value value)
        => Binary(J.IrOp.ShiftArithmetic, Shl(value, 16), U(16));
    private bool TryEmitArithmetic()
    {
        switch (_kind)
        {
            case K.Add:
                Register(Rn, Add(Register(Rn), Register(Rm)));
                break;
            case K.Addi:
                Register(Rn, Add(Register(Rn), U(unchecked((uint)(sbyte)_opcode))));
                break;
            case K.Sub:
                Register(Rn, Sub(Register(Rn), Register(Rm)));
                break;
            case K.Neg:
                Register(Rn, Sub(U(0), Register(Rm)));
                break;
            case K.Dt:
            {
                J.Value result = Sub(Register(Rn), U(1));
                Register(Rn, result);
                SetT(Equal(result, 0));
                break;
            }
            case K.Addc:
            {
                J.Value destination = Register(Rn);
                J.Value first = Add(Register(Rm), destination);
                J.Value result = Add(first, T);
                Register(Rn, result);
                SetT(Or(Binary(J.IrOp.LessUnsigned, first, destination),
                    Binary(J.IrOp.LessUnsigned, result, first)));
                break;
            }
            case K.Subc:
            {
                J.Value destination = Register(Rn);
                J.Value first = Sub(destination, Register(Rm));
                J.Value result = Sub(first, T);
                Register(Rn, result);
                SetT(Or(Binary(J.IrOp.LessUnsigned, destination, first),
                    Binary(J.IrOp.LessUnsigned, first, result)));
                break;
            }
            case K.Negc:
            {
                J.Value first = Sub(U(0), Register(Rm));
                J.Value result = Sub(first, T);
                Register(Rn, result);
                SetT(Or(NonZero(first), Binary(J.IrOp.LessUnsigned, first, result)));
                break;
            }
            case K.Addv:
            case K.Subv:
            {
                J.Value destination = Register(Rn);
                J.Value source = Register(Rm);
                bool subtract = _kind == K.Subv;
                J.Value result = subtract ? Sub(destination, source) : Add(destination, source);
                J.Value operands = subtract ? Xor(destination, source) : Not(Xor(destination, source));
                J.Value overflow = Binary(J.IrOp.And, operands, Xor(destination, result));
                Register(Rn, result);
                SetT(Shr(overflow, 31));
                break;
            }
            case K.Mull:
                Store(N.Word.MultiplyLow, Binary(J.IrOp.Multiply, Register(Rn), Register(Rm)));
                Sequential(2);
                return true;
            case K.Mulu:
                Store(N.Word.MultiplyLow, Binary(J.IrOp.Multiply,
                    And(Register(Rn), ushort.MaxValue), And(Register(Rm), ushort.MaxValue)));
                break;
            case K.Muls:
                Store(N.Word.MultiplyLow, Binary(J.IrOp.Multiply,
                    SignedWord(Register(Rn)), SignedWord(Register(Rm))));
                break;
            default:
                return false;
        }
        Sequential();
        return true;
    }
}
