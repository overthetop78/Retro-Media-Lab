using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Arithmetic = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationArithmetic;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private void OperandException(int vector, bool memory)
        {
            BeginIf(Equal(Load(C68kConstants.Word.Supervisor), 0));
            SwapStacks();
            EndIf();
            if (memory) PostIo();
            ExceptionBody(vector);
        }
        private bool TryEmitCheck()
        {
            if ((_tag & C68kConstants.LeaMask) != C68kConstants.ChkTag) return false;
            Dynarec.Value source = ReadSource(M68000Constants.WordBits, out bool memory);
            Dynarec.Value value = ReadRegister(false, RegisterX, M68000Constants.WordBits);
            // Source value is ushort before its signed comparison: no negative
            // value can arise there. Retain the source's unsigned bound check.
            BeginIf(B(Dynarec.IrOp.LessUnsigned, source, value));
            Store(C68kConstants.Word.Negative, Shr(value, M68000Constants.ByteBits));
            OperandException(CheckException, memory);
            EndIf();
            PostIo();
            Ret();
            return true;
        }
        private bool TryEmitMultiply()
        {
            ushort form = (ushort)(_tag & C68kConstants.LeaMask);
            if (form is not (C68kConstants.MultiplyUnsignedTag or C68kConstants.MultiplySignedTag)) return false;
            bool signed = form == C68kConstants.MultiplySignedTag;
            Dynarec.Value source = ReadSource(M68000Constants.WordBits, out bool memory);
            Dynarec.Value destination = ReadRegister(false, RegisterX, M68000Constants.WordBits);
            if (signed)
            {
                source = M68000Arithmetic.SignExtend(_b, source, M68000Constants.WordBits);
                destination = M68000Arithmetic.SignExtend(_b, destination, M68000Constants.WordBits);
            }
            Dynarec.Value result = B(Dynarec.IrOp.Multiply, destination, source);
            WriteLogicalFlags(result, M68000Constants.LongBits);
            WriteRegister(false, RegisterX, result);
            if (memory) PostIo();
            Ret();
            return true;
        }
        private bool TryEmitDivide()
        {
            ushort form = (ushort)(_tag & C68kConstants.LeaMask);
            if (form is not (C68kConstants.DivideUnsignedTag or C68kConstants.DivideSignedTag)) return false;
            bool signed = form == C68kConstants.DivideSignedTag;
            C68kOpcodeMetadata.DivisionDebits debit = C68kOpcodeMetadata.GetDivisionDebits(_tag);
            Dynarec.Value source = ReadSource(M68000Constants.WordBits, out bool memory);
            if (signed) source = M68000Arithmetic.SignExtend(_b, source, M68000Constants.WordBits);
            BeginIf(Equal(source, 0));
            OperandException(ZeroDivideException, memory);
            PostIo();
            Ret(U(debit.Zero));
            EndIf();

            Dynarec.Value destination = ReadRegister(false, RegisterX);
            if (signed)
            {
                Dynarec.Value exceptional = B(Dynarec.IrOp.And, Equal(destination, C68kConstants.SignedMinimum), Equal(source, uint.MaxValue));
                BeginIf(exceptional);
                Store(C68kConstants.Word.NotZero, U(0));
                Store(C68kConstants.Word.Negative, U(0));
                Store(C68kConstants.Word.Overflow, U(0));
                Store(C68kConstants.Word.Carry, U(0));
                WriteRegister(false, RegisterX, U(0));
                Ret(U(debit.SignedSpecial));
                EndIf();
            }
            Dynarec.Value quotient = signed
                ? M68000Arithmetic.DivideSigned(_b, destination, source)
                : M68000Arithmetic.DivideUnsigned(_b, destination, source);
            Dynarec.Value remainder = Sub(destination, B(Dynarec.IrOp.Multiply, quotient, source));
            Dynarec.Value overflow = signed
                ? Or(B(Dynarec.IrOp.LessSigned, U(C68kConstants.SignedWordMaximum), quotient),
                     B(Dynarec.IrOp.LessSigned, quotient, U(C68kConstants.SignedWordMinimum)))
                : NonZero(And(quotient, ~M68000Constants.WordMask));
            BeginIf(overflow);
            Store(C68kConstants.Word.Overflow, U(M68000Constants.OverflowFlag));
            Ret(U(debit.Overflow));
            EndIf();

            Dynarec.Value low = And(quotient, M68000Constants.WordMask);
            Store(C68kConstants.Word.NotZero, low);
            Store(C68kConstants.Word.Negative, Shr(low, M68000Constants.ByteBits));
            Store(C68kConstants.Word.Overflow, U(0));
            Store(C68kConstants.Word.Carry, U(0));
            WriteRegister(false, RegisterX, Or(low, Shl(remainder, M68000Constants.WordBits)));
            // No PostIo here: the current DIV handlers intentionally return
            // directly on success, overflow and the signed special case.
            Ret(U(debit.Normal));
            return true;
        }
    }
}
