using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using A = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrArithmetic;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private void OperandException(int vector, bool memory)
        {
            _b.BeginIf(Equal(Load(N.Word.Supervisor), 0));
            SwapStacks();
            _b.EndIf();
            if (memory) PostIo();
            ExceptionBody(vector);
        }
        private bool TryEmitCheck()
        {
            if ((_tag & N.LeaMask) != N.ChkTag) return false;
            J.Value source = ReadSource(C.WordBits, out bool memory);
            J.Value value = ReadRegister(false, RegisterX, C.WordBits);
            // Source value is ushort before its signed comparison: no negative
            // value can arise there. Retain the source's unsigned bound check.
            _b.BeginIf(B(J.IrOp.LessUnsigned, source, value));
            Store(N.Word.Negative, Shr(value, C.ByteBits));
            OperandException(CheckException, memory);
            _b.EndIf();
            PostIo();
            Ret();
            return true;
        }
        private bool TryEmitMultiply()
        {
            ushort form = (ushort)(_tag & N.LeaMask);
            if (form is not (N.MultiplyUnsignedTag or N.MultiplySignedTag)) return false;
            bool signed = form == N.MultiplySignedTag;
            J.Value source = ReadSource(C.WordBits, out bool memory);
            J.Value destination = ReadRegister(false, RegisterX, C.WordBits);
            if (signed)
            {
                source = A.SignExtend(_b, source, C.WordBits);
                destination = A.SignExtend(_b, destination, C.WordBits);
            }
            J.Value result = B(J.IrOp.Multiply, destination, source);
            WriteLogicalFlags(result, C.LongBits);
            WriteRegister(false, RegisterX, result);
            if (memory) PostIo();
            Ret();
            return true;
        }
        private bool TryEmitDivide()
        {
            ushort form = (ushort)(_tag & N.LeaMask);
            if (form is not (N.DivideUnsignedTag or N.DivideSignedTag)) return false;
            bool signed = form == N.DivideSignedTag;
            C68kOpcodeMetadata.DivisionDebits debit = C68kOpcodeMetadata.GetDivisionDebits(_tag);
            J.Value source = ReadSource(C.WordBits, out bool memory);
            if (signed) source = A.SignExtend(_b, source, C.WordBits);
            _b.BeginIf(Equal(source, 0));
            OperandException(ZeroDivideException, memory);
            PostIo();
            Ret(U(debit.Zero));
            _b.EndIf();

            J.Value destination = ReadRegister(false, RegisterX);
            if (signed)
            {
                J.Value exceptional = B(J.IrOp.And, Equal(destination, N.SignedMinimum), Equal(source, uint.MaxValue));
                _b.BeginIf(exceptional);
                Store(N.Word.NotZero, U(0));
                Store(N.Word.Negative, U(0));
                Store(N.Word.Overflow, U(0));
                Store(N.Word.Carry, U(0));
                WriteRegister(false, RegisterX, U(0));
                Ret(U(debit.SignedSpecial));
                _b.EndIf();
            }
            J.Value quotient = B(signed ? J.IrOp.DivideSigned32 : J.IrOp.DivideUnsigned32, destination, source);
            J.Value remainder = Sub(destination, B(J.IrOp.Multiply, quotient, source));
            J.Value overflow = signed
                ? Or(B(J.IrOp.LessSigned, U(N.SignedWordMaximum), quotient),
                     B(J.IrOp.LessSigned, quotient, U(N.SignedWordMinimum)))
                : NonZero(And(quotient, ~C.WordMask));
            _b.BeginIf(overflow);
            Store(N.Word.Overflow, U(C.OverflowFlag));
            Ret(U(debit.Overflow));
            _b.EndIf();

            J.Value low = And(quotient, C.WordMask);
            Store(N.Word.NotZero, low);
            Store(N.Word.Negative, Shr(low, C.ByteBits));
            Store(N.Word.Overflow, U(0));
            Store(N.Word.Carry, U(0));
            WriteRegister(false, RegisterX, Or(low, Shl(remainder, C.WordBits)));
            // No PostIo here: the current DIV handlers intentionally return
            // directly on success, overflow and the signed special case.
            Ret(U(debit.Normal));
            return true;
        }
    }
}
