using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh1CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.SH1.Sh1CompilationConstants;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Enums.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.SH1;

internal sealed partial class Sh1NativeInstructionEmitter
{
    private Dynarec.Value SignedWord(Dynarec.Value value)
        => Binary(Dynarec.IrOp.ShiftArithmetic, Shl(value, 16), U(16));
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
                Dynarec.Value result = Sub(Register(Rn), U(1));
                Register(Rn, result);
                SetT(Equal(result, 0));
                break;
            }
            case InstructionKind.Addc:
            {
                Dynarec.Value destination = Register(Rn);
                Dynarec.Value first = Add(Register(Rm), destination);
                Dynarec.Value result = Add(first, T);
                Register(Rn, result);
                SetT(Or(Binary(Dynarec.IrOp.LessUnsigned, first, destination),
                    Binary(Dynarec.IrOp.LessUnsigned, result, first)));
                break;
            }
            case InstructionKind.Subc:
            {
                Dynarec.Value destination = Register(Rn);
                Dynarec.Value first = Sub(destination, Register(Rm));
                Dynarec.Value result = Sub(first, T);
                Register(Rn, result);
                SetT(Or(Binary(Dynarec.IrOp.LessUnsigned, destination, first),
                    Binary(Dynarec.IrOp.LessUnsigned, first, result)));
                break;
            }
            case InstructionKind.Negc:
            {
                Dynarec.Value first = Sub(U(0), Register(Rm));
                Dynarec.Value result = Sub(first, T);
                Register(Rn, result);
                SetT(Or(NonZero(first), Binary(Dynarec.IrOp.LessUnsigned, first, result)));
                break;
            }
            case InstructionKind.Addv:
            case InstructionKind.Subv:
            {
                Dynarec.Value destination = Register(Rn);
                Dynarec.Value source = Register(Rm);
                bool subtract = _kind == InstructionKind.Subv;
                Dynarec.Value result = subtract ? Sub(destination, source) : Add(destination, source);
                Dynarec.Value operands = subtract ? Xor(destination, source) : Not(Xor(destination, source));
                Dynarec.Value overflow = Binary(Dynarec.IrOp.And, operands, Xor(destination, result));
                Register(Rn, result);
                SetT(Shr(overflow, 31));
                break;
            }
            case InstructionKind.Mull:
                Store(Sh1CompilationConstants.Word.MultiplyLow, Binary(Dynarec.IrOp.Multiply, Register(Rn), Register(Rm)));
                Sequential(2);
                return true;
            case InstructionKind.Mulu:
                Store(Sh1CompilationConstants.Word.MultiplyLow, Binary(Dynarec.IrOp.Multiply,
                    And(Register(Rn), ushort.MaxValue), And(Register(Rm), ushort.MaxValue)));
                break;
            case InstructionKind.Muls:
                Store(Sh1CompilationConstants.Word.MultiplyLow, Binary(Dynarec.IrOp.Multiply,
                    SignedWord(Register(Rn)), SignedWord(Register(Rm))));
                break;
            default:
                return false;
        }
        Sequential();
        return true;
    }
}
