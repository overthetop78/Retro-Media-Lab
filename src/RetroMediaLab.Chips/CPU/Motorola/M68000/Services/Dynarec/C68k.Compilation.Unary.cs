using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Arithmetic = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationArithmetic;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private bool TryEmitSwapExtend()
        {
            Dynarec.Value source;
            Dynarec.Value result;
            switch (_tag)
            {
                case C68kConstants.SwapTag:
                    source = ReadRegister(address: false, SourceRegister);
                    result = Or(Shr(source, M68000Constants.WordBits), Shl(source, M68000Constants.WordBits));
                    WriteLogicalFlags(result, M68000Constants.LongBits);
                    WriteRegister(address: false, SourceRegister, result);
                    break;
                case C68kConstants.ExtendWordTag:
                    source = ReadRegister(address: false, SourceRegister);
                    result = M68000Arithmetic.SignExtend(_b, source, M68000Constants.ByteBits);
                    Store(C68kConstants.Word.Carry, U(0));
                    Store(C68kConstants.Word.Overflow, U(0));
                    Store(C68kConstants.Word.NotZero, result);
                    Store(C68kConstants.Word.Negative, result);
                    WriteRegisterSized(address: false, SourceRegister, result, M68000Constants.WordBits);
                    break;
                case C68kConstants.ExtendLongTag:
                    source = ReadRegister(address: false, SourceRegister);
                    result = M68000Arithmetic.SignExtend(_b, source, M68000Constants.WordBits);
                    Store(C68kConstants.Word.Carry, U(0));
                    Store(C68kConstants.Word.Overflow, U(0));
                    Store(C68kConstants.Word.NotZero, result);
                    Store(C68kConstants.Word.Negative, Shr(result, M68000Constants.ByteBits));
                    WriteRegister(address: false, SourceRegister, result);
                    break;
                default: return false;
            }
            Ret();
            return true;
        }

        private bool TryEmitUnary()
        {
            if (_tag == C68kConstants.IllegalTag) return false;
            var operation = (C68kConstants.UnaryOperation)(_tag & C68kConstants.OperationFamilyMask);
            if (operation is not (C68kConstants.UnaryOperation.NegateExtend or C68kConstants.UnaryOperation.Clear or
                C68kConstants.UnaryOperation.Negate or C68kConstants.UnaryOperation.Not or C68kConstants.UnaryOperation.Test)) return false;
            bool tas = (_tag & C68kConstants.OperandFormMask) == C68kConstants.TasTag;
            int size = (_opcode >> C68kConstants.InstructionSizeShift) & C68kConstants.InstructionSizeMask;
            if (size == C68kConstants.InstructionSizeMask && !tas) return false; // SR/CCR forms.
            int bits = tas ? M68000Constants.ByteBits : OperandBits();
            OperandLocation destination = ResolveOperand(SourceMode, SourceRegister, bits);
            if (operation == C68kConstants.UnaryOperation.Clear)
            {
                Store(C68kConstants.Word.Negative, U(0));
                Store(C68kConstants.Word.NotZero, U(0));
                Store(C68kConstants.Word.Overflow, U(0));
                Store(C68kConstants.Word.Carry, U(0));
                if (destination.IsMemory) PreIo();
                WriteOperand(destination, U(0), bits);
                if (destination.IsMemory) PostIo();
                Ret();
                return true;
            }

            if (destination.IsMemory) PreIo();
            Dynarec.Value source = ReadOperand(destination, bits);
            switch (operation)
            {
                case C68kConstants.UnaryOperation.Negate:
                case C68kConstants.UnaryOperation.NegateExtend:
                    M68000Arithmetic.Result arithmetic = Arithmetic(source, U(0), bits, subtract: true,
                        extend: operation == C68kConstants.UnaryOperation.NegateExtend);
                    WriteArithmeticFlags(arithmetic.Flags, extend: true);
                    WriteOperand(destination, arithmetic.WideValue, bits);
                    break;
                case C68kConstants.UnaryOperation.Not:
                    Dynarec.Value result = Not(source);
                    Store(C68kConstants.Word.Carry, U(0));
                    Store(C68kConstants.Word.Overflow, U(0));
                    Store(C68kConstants.Word.Negative, Shr(result, (uint)(bits - M68000Constants.ByteBits)));
                    Store(C68kConstants.Word.NotZero, M68000Arithmetic.Truncate(_b, result, bits));
                    WriteOperand(destination, result, bits);
                    break;
                case C68kConstants.UnaryOperation.Test:
                    WriteLogicalFlags(source, bits);
                    if (tas) WriteOperand(destination, Or(source, U(M68000Constants.NegativeFlag)), M68000Constants.ByteBits);
                    break;
                default: throw new InvalidOperationException(C68kConstants.StateError);
            }
            if (destination.IsMemory) PostIo();
            Ret();
            return true;
        }
    }
}
