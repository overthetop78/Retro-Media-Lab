using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000JitConstants;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using A = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrArithmetic;
using M = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000InstructionMetadata;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private void EmitMultiply(bool signed)
        {
            RegisterReference destination = DataX;
            J.Value source = ReadSource(_descriptor.First, C.WordBits);
            J.Value value = Read(destination, C.WordBits);
            if (signed)
            {
                source = A.SignExtend(_b, source, C.WordBits);
                value = A.SignExtend(_b, value, C.WordBits);
            }
            J.Value result = Binary(J.IrOp.Multiply, source, value);
            Call(signed ? N.Helper.MulsTiming : N.Helper.MuluTiming, source);
            Write(destination, result);
            WriteFlags(A.Logical(_b, result, C.LongBits).Flags, extend: false);
        }
        private void GuardDivisor(J.Value source)
        {
            Scratch(N.Temporary.Fault, Const((uint)N.Fault.DivideZero));
            _b.Guard(Equal(source, 0), CurrentDestination(), J.Exit.Fault, 0);
        }
        private J.Value PackDivision(J.Value quotient, J.Value remainder)
            => Or(And(quotient, C.WordMask), ShiftLeft(remainder, C.WordBits));
        private void WriteDivisionResult(RegisterReference destination, J.Value quotient,
            J.Value remainder, J.Value valid)
        {
            Store(N.NotZero, _b.Choose(valid, quotient, Load(N.NotZero)));
            Store(N.Negative, _b.Choose(valid, ShiftRight(quotient, C.ByteBits), Const(C.NegativeFlag)));
            Store(N.Overflow, _b.Choose(valid, Const(0), Const(C.OverflowFlag)));
            Store(N.Carry, Const(0));
            Write(destination, _b.Choose(valid, PackDivision(quotient, remainder), Read(destination)));
        }
        private void EmitUnsignedDivide()
        {
            RegisterReference destination = DataX;
            J.Value source = ReadSource(_descriptor.First, C.WordBits);
            GuardDivisor(source);
            J.Value dividend = Read(destination);
            J.Value quotient = Binary(J.IrOp.DivideUnsigned32, dividend, source);
            J.Value remainder = Sub(dividend, Binary(J.IrOp.Multiply, quotient, source));
            J.Value valid = Binary(J.IrOp.LessUnsigned, quotient, Const(C.WordMask + 1u));
            Call(N.Helper.DivuTiming, valid, Read(destination), source);
            WriteDivisionResult(destination, quotient, remainder, valid);
        }
        private void EmitSignedDivide()
        {
            RegisterReference destination = DataX;
            J.Value source = A.SignExtend(_b, ReadSource(_descriptor.First, C.WordBits), C.WordBits);
            GuardDivisor(source);
            Call(N.Helper.DivsTiming, Read(destination), source);
            J.Value dividend = Read(destination);
            J.Value special = Binary(J.IrOp.And,
                Equal(dividend, 1u << (C.LongBits - 1)), Equal(source, uint.MaxValue));
            J.Value rawQuotient = Binary(J.IrOp.DivideSigned32, dividend, source);
            J.Value quotient = _b.Choose(special, Const(0), rawQuotient);
            J.Value remainder = _b.Choose(special, Const(0),
                Sub(Read(destination), Binary(J.IrOp.Multiply, rawQuotient, source)));
            J.Value valid = Binary(J.IrOp.Equal, quotient, A.SignExtend(_b, quotient, C.WordBits));
            WriteDivisionResult(destination, quotient, remainder, valid);
        }
        private bool TryEmitMultiplyDivide()
        {
            switch (_descriptor.Operation)
            {
                case M.Operation.Mulu: EmitMultiply(signed: false); return true;
                case M.Operation.Muls: EmitMultiply(signed: true); return true;
                case M.Operation.Divu: EmitUnsignedDivide(); return true;
                case M.Operation.Divs: EmitSignedDivide(); return true;
                default: return false;
            }
        }
    }
}
