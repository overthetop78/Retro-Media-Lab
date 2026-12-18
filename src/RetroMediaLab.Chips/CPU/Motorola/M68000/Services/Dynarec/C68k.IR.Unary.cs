using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using A = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrArithmetic;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private bool TryEmitSwapExtend()
        {
            J.Value source;
            J.Value result;
            switch (_tag)
            {
                case N.SwapTag:
                    source = ReadRegister(address: false, SourceRegister);
                    result = Or(Shr(source, C.WordBits), Shl(source, C.WordBits));
                    WriteLogicalFlags(result, C.LongBits);
                    WriteRegister(address: false, SourceRegister, result);
                    break;
                case N.ExtendWordTag:
                    source = ReadRegister(address: false, SourceRegister);
                    result = A.SignExtend(_b, source, C.ByteBits);
                    Store(N.Word.Carry, U(0));
                    Store(N.Word.Overflow, U(0));
                    Store(N.Word.NotZero, result);
                    Store(N.Word.Negative, result);
                    WriteRegisterSized(address: false, SourceRegister, result, C.WordBits);
                    break;
                case N.ExtendLongTag:
                    source = ReadRegister(address: false, SourceRegister);
                    result = A.SignExtend(_b, source, C.WordBits);
                    Store(N.Word.Carry, U(0));
                    Store(N.Word.Overflow, U(0));
                    Store(N.Word.NotZero, result);
                    Store(N.Word.Negative, Shr(result, C.ByteBits));
                    WriteRegister(address: false, SourceRegister, result);
                    break;
                default: return false;
            }
            Ret();
            return true;
        }

        private bool TryEmitUnary()
        {
            if (_tag == N.IllegalTag) return false;
            var operation = (N.UnaryOperation)(_tag & N.OperationFamilyMask);
            if (operation is not (N.UnaryOperation.NegateExtend or N.UnaryOperation.Clear or
                N.UnaryOperation.Negate or N.UnaryOperation.Not or N.UnaryOperation.Test)) return false;
            bool tas = (_tag & N.OperandFormMask) == N.TasTag;
            int size = (_opcode >> N.InstructionSizeShift) & N.InstructionSizeMask;
            if (size == N.InstructionSizeMask && !tas) return false; // SR/CCR forms.
            int bits = tas ? C.ByteBits : OperandBits();
            OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, bits);
            if (operation == N.UnaryOperation.Clear)
            {
                Store(N.Word.Negative, U(0));
                Store(N.Word.NotZero, U(0));
                Store(N.Word.Overflow, U(0));
                Store(N.Word.Carry, U(0));
                if (destination.IsMemory) PreIo();
                WriteOperand(destination, U(0), bits);
                if (destination.IsMemory) PostIo();
                Ret();
                return true;
            }

            if (destination.IsMemory) PreIo();
            J.Value source = ReadOperand(destination, bits);
            switch (operation)
            {
                case N.UnaryOperation.Negate:
                case N.UnaryOperation.NegateExtend:
                    A.Result arithmetic = Arithmetic(source, U(0), bits, subtract: true,
                        extend: operation == N.UnaryOperation.NegateExtend);
                    WriteArithmeticFlags(arithmetic.Flags, extend: true);
                    WriteOperand(destination, arithmetic.WideValue, bits);
                    break;
                case N.UnaryOperation.Not:
                    J.Value result = Not(source);
                    Store(N.Word.Carry, U(0));
                    Store(N.Word.Overflow, U(0));
                    Store(N.Word.Negative, Shr(result, (uint)(bits - C.ByteBits)));
                    Store(N.Word.NotZero, A.Truncate(_b, result, bits));
                    WriteOperand(destination, result, bits);
                    break;
                case N.UnaryOperation.Test:
                    WriteLogicalFlags(source, bits);
                    if (tas) WriteOperand(destination, Or(source, U(C.NegativeFlag)), C.ByteBits);
                    break;
                default: throw new InvalidOperationException(N.StateError);
            }
            if (destination.IsMemory) PostIo();
            Ret();
            return true;
        }
    }
}
