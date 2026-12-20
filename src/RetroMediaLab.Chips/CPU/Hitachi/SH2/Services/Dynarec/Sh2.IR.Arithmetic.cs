using DynarecApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Sh2JitConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2JitConstants;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed partial class Sh2NativeInstructionEmitter
{
    private DynarecApi.Value SignedWord(DynarecApi.Value value)
        => Binary(DynarecApi.IrOp.ShiftArithmetic, Shl(value, 16), U(16));
    private bool TryEmitArithmetic()
    {
        switch (_kind)
        {
            case InstructionKind.Add:
                Register(Rn, Add(Register(Rn), Register(Rm)));
                break;
            case InstructionKind.Addi:
                Register(Rn, Add(Register(Rn), U(unchecked((uint)(sbyte)_opcode))));
                break;
            case InstructionKind.Sub:
                Register(Rn, Sub(Register(Rn), Register(Rm)));
                break;
            case InstructionKind.Neg:
                Register(Rn, Sub(U(0), Register(Rm)));
                break;
            case InstructionKind.Dt:
            {
                DynarecApi.Value result = Sub(Register(Rn), U(1));
                Register(Rn, result);
                SetT(Equal(result, 0));
                break;
            }
            case InstructionKind.Addc:
            {
                DynarecApi.Value destination = Register(Rn);
                DynarecApi.Value first = Add(Register(Rm), destination);
                DynarecApi.Value result = Add(first, T);
                Register(Rn, result);
                SetT(Or(Binary(DynarecApi.IrOp.LessUnsigned, first, destination),
                    Binary(DynarecApi.IrOp.LessUnsigned, result, first)));
                break;
            }
            case InstructionKind.Subc:
            {
                DynarecApi.Value destination = Register(Rn);
                DynarecApi.Value first = Sub(destination, Register(Rm));
                DynarecApi.Value result = Sub(first, T);
                Register(Rn, result);
                SetT(Or(Binary(DynarecApi.IrOp.LessUnsigned, destination, first),
                    Binary(DynarecApi.IrOp.LessUnsigned, first, result)));
                break;
            }
            case InstructionKind.Negc:
            {
                DynarecApi.Value first = Sub(U(0), Register(Rm));
                DynarecApi.Value result = Sub(first, T);
                Register(Rn, result);
                SetT(Or(NonZero(first), Binary(DynarecApi.IrOp.LessUnsigned, first, result)));
                break;
            }
            case InstructionKind.Addv:
            case InstructionKind.Subv:
            {
                DynarecApi.Value destination = Register(Rn);
                DynarecApi.Value source = Register(Rm);
                bool subtract = _kind == InstructionKind.Subv;
                DynarecApi.Value result = subtract ? Sub(destination, source) : Add(destination, source);
                DynarecApi.Value operands = subtract ? Xor(destination, source) : Not(Xor(destination, source));
                DynarecApi.Value overflow = Binary(DynarecApi.IrOp.And, operands, Xor(destination, result));
                Register(Rn, result);
                SetT(Shr(overflow, 31));
                break;
            }
            case InstructionKind.Mull:
                Store(Sh2JitConstants.Word.MultiplyLow, Binary(DynarecApi.IrOp.Multiply, Register(Rn), Register(Rm)));
                Sequential(2);
                return true;
            case InstructionKind.Mulu:
                Store(Sh2JitConstants.Word.MultiplyLow, Binary(DynarecApi.IrOp.Multiply,
                    And(Register(Rn), ushort.MaxValue), And(Register(Rm), ushort.MaxValue)));
                break;
            case InstructionKind.Muls:
                Store(Sh2JitConstants.Word.MultiplyLow, Binary(DynarecApi.IrOp.Multiply,
                    SignedWord(Register(Rn)), SignedWord(Register(Rm))));
                break;
            default:
                return false;
        }
        Sequential();
        return true;
    }
}
