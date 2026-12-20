using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using M68000Arithmetic = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationArithmetic;
using M68000Metadata = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000InstructionMetadata;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private void EmitMultiply(bool signed)
        {
            RegisterReference destination = DataX;
            Dynarec.Value source = ReadSource(_descriptor.First, M68000Constants.WordBits);
            Dynarec.Value value = Read(destination, M68000Constants.WordBits);
            if (signed)
            {
                source = M68000Arithmetic.SignExtend(_b, source, M68000Constants.WordBits);
                value = M68000Arithmetic.SignExtend(_b, value, M68000Constants.WordBits);
            }
            Dynarec.Value result = Binary(Dynarec.IrOp.Multiply, source, value);
            Call(signed ? M68000NativeConstants.Helper.MulsTiming : M68000NativeConstants.Helper.MuluTiming, source);
            Write(destination, result);
            WriteFlags(M68000Arithmetic.Logical(_b, result, M68000Constants.LongBits).Flags, extend: false);
        }
        private void GuardDivisor(Dynarec.Value source)
        {
            Scratch(M68000NativeConstants.Temporary.Fault, Const((uint)M68000NativeConstants.Fault.DivideZero));
            ExitWhen(Equal(source, 0), CurrentDestination(), Dynarec.ExitReason.Service);
        }
        private Dynarec.Value PackDivision(Dynarec.Value quotient, Dynarec.Value remainder)
            => Or(And(quotient, M68000Constants.WordMask), ShiftLeft(remainder, M68000Constants.WordBits));
        private void WriteDivisionResult(RegisterReference destination, Dynarec.Value quotient,
            Dynarec.Value remainder, Dynarec.Value valid)
        {
            Store(M68000NativeConstants.NotZero, Choose(valid, quotient, Load(M68000NativeConstants.NotZero)));
            Store(M68000NativeConstants.Negative, Choose(valid, ShiftRight(quotient, M68000Constants.ByteBits), Const(M68000Constants.NegativeFlag)));
            Store(M68000NativeConstants.Overflow, Choose(valid, Const(0), Const(M68000Constants.OverflowFlag)));
            Store(M68000NativeConstants.Carry, Const(0));
            Write(destination, Choose(valid, PackDivision(quotient, remainder), Read(destination)));
        }
        private void EmitUnsignedDivide()
        {
            RegisterReference destination = DataX;
            Dynarec.Value source = ReadSource(_descriptor.First, M68000Constants.WordBits);
            GuardDivisor(source);
            Dynarec.Value dividend = Read(destination);
            Dynarec.Value quotient = M68000Arithmetic.DivideUnsigned(_b, dividend, source);
            Dynarec.Value remainder = Sub(dividend, Binary(Dynarec.IrOp.Multiply, quotient, source));
            Dynarec.Value valid = Binary(Dynarec.IrOp.LessUnsigned, quotient, Const(M68000Constants.WordMask + 1u));
            Call(M68000NativeConstants.Helper.DivuTiming, valid, Read(destination), source);
            WriteDivisionResult(destination, quotient, remainder, valid);
        }
        private void EmitSignedDivide()
        {
            RegisterReference destination = DataX;
            Dynarec.Value source = M68000Arithmetic.SignExtend(_b, ReadSource(_descriptor.First, M68000Constants.WordBits), M68000Constants.WordBits);
            GuardDivisor(source);
            Call(M68000NativeConstants.Helper.DivsTiming, Read(destination), source);
            Dynarec.Value dividend = Read(destination);
            Dynarec.Value special = Binary(Dynarec.IrOp.And,
                Equal(dividend, 1u << (M68000Constants.LongBits - 1)), Equal(source, uint.MaxValue));
            Dynarec.Value rawQuotient = M68000Arithmetic.DivideSigned(_b, dividend, source);
            Dynarec.Value quotient = Choose(special, Const(0), rawQuotient);
            Dynarec.Value remainder = Choose(special, Const(0),
                Sub(Read(destination), Binary(Dynarec.IrOp.Multiply, rawQuotient, source)));
            Dynarec.Value valid = Binary(Dynarec.IrOp.Equal, quotient, M68000Arithmetic.SignExtend(_b, quotient, M68000Constants.WordBits));
            WriteDivisionResult(destination, quotient, remainder, valid);
        }
        private bool TryEmitMultiplyDivide()
        {
            switch (_descriptor.Operation)
            {
                case M68000Metadata.Operation.Mulu: EmitMultiply(signed: false); return true;
                case M68000Metadata.Operation.Muls: EmitMultiply(signed: true); return true;
                case M68000Metadata.Operation.Divu: EmitUnsignedDivide(); return true;
                case M68000Metadata.Operation.Divs: EmitSignedDivide(); return true;
                default: return false;
            }
        }
    }
}
