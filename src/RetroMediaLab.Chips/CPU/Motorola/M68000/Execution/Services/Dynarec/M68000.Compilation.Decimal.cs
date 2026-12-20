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
        private M68000Arithmetic.Result DecimalResult(Dynarec.Value source, Dynarec.Value destination, bool subtract)
        {
            Dynarec.Value x = And(ShiftRight(Load(M68000NativeConstants.Extend), M68000Constants.CarryShift), 1);
            Dynarec.Value low = subtract
                ? Sub(Sub(And(destination, 15), And(source, 15)), x)
                : Add(Add(And(source, 15), And(destination, 15)), x);
            Dynarec.Value correction = Choose(Binary(Dynarec.IrOp.LessUnsigned,
                Const(subtract ? 15u : 9u), low), Const(6), Const(0));
            Dynarec.Value uncorrected = subtract
                ? Add(low, Sub(And(destination, 0xf0), And(source, 0xf0)))
                : Add(low, Add(And(source, 0xf0), And(destination, 0xf0)));
            Dynarec.Value carry, result, overflow, negative;
            if (subtract)
            {
                Dynarec.Value borrow = Binary(Dynarec.IrOp.LessUnsigned, Const(M68000Constants.ByteMask), uncorrected);
                carry = Or(borrow, Binary(Dynarec.IrOp.LessUnsigned, uncorrected, correction));
                Dynarec.Value adjusted = Choose(borrow, Add(uncorrected, Const(160)), uncorrected);
                result = And(Sub(adjusted, correction), M68000Constants.ByteMask);
                overflow = Binary(Dynarec.IrOp.And, uncorrected, Not(result));
                negative = result;
            }
            else
            {
                Dynarec.Value adjusted = Add(uncorrected, correction);
                carry = Binary(Dynarec.IrOp.LessUnsigned, Const(159), adjusted);
                Dynarec.Value wide = Choose(carry, Sub(adjusted, Const(160)), adjusted);
                overflow = Binary(Dynarec.IrOp.And, Not(uncorrected), wide);
                negative = wide;
                result = And(wide, M68000Constants.ByteMask);
            }
            return new(result, new M68000Arithmetic.Flags(negative, Or(Load(M68000NativeConstants.NotZero), result),
                overflow, ShiftLeft(carry, M68000Constants.CarryShift)));
        }
        private void EmitDecimal(bool subtract)
        {
            if (_descriptor.First == M68000Metadata.Form.Rr)
            {
                RegisterReference destination = DataX;
                Dynarec.Value source = Read(DataY);
                Dynarec.Value value = Read(destination);
                M68000Arithmetic.Result result = DecimalResult(source, value, subtract);
                WriteFlags(result.Flags, extend: true);
                WriteSized(destination, result.Value, M68000Constants.ByteBits);
            }
            else if (_descriptor.First == M68000Metadata.Form.Mm)
            {
                M68000Metadata.Form variant = _descriptor.Second;
                Dynarec.Value source = ReadSource(PairStepForm(variant, x: false, decrement: true), M68000Constants.ByteBits);
                OperandLocation destination = ResolveOperand(PairStepForm(variant, x: true, decrement: true), M68000Constants.ByteBits, x: true);
                Dynarec.Value value = ReadOperand(destination, M68000Constants.ByteBits);
                M68000Arithmetic.Result result = DecimalResult(source, value, subtract);
                WriteFlags(result.Flags, extend: true);
                WriteOperand(destination, result.Value, M68000Constants.ByteBits);
            }
            else throw new InvalidOperationException(M68000NativeConstants.StateError);
        }
        private void EmitNegateDecimal()
        {
            OperandLocation destination = ResolveOperand(_descriptor.First, M68000Constants.ByteBits);
            Dynarec.Value value = ReadOperand(destination, M68000Constants.ByteBits);
            Dynarec.Value raw = Sub(Sub(Const(0), value), And(ShiftRight(Load(M68000NativeConstants.Extend), M68000Constants.CarryShift), 1));
            Dynarec.Value nonzero = NonZero(raw);
            Dynarec.Value lowZero = Equal(And(Or(raw, value), 15), 0);
            Dynarec.Value corrected = Choose(lowZero, Add(And(raw, 0xf0), Const(6)), raw);
            corrected = And(Add(corrected, Const(154)), M68000Constants.ByteMask);
            Store(M68000NativeConstants.Overflow, Choose(nonzero, Binary(Dynarec.IrOp.And, raw, Not(corrected)), Const(0)));
            if (destination.IsRegister)
            {
                Dynarec.Value old = Read(destination.Register);
                Write(destination.Register, Choose(nonzero,
                    M68000Arithmetic.MergeRegister(_b, old, corrected, M68000Constants.ByteBits), old));
            }
            else Call(M68000NativeConstants.Helper.ConditionalWrite8, nonzero, destination.Address, corrected);
            Store(M68000NativeConstants.NotZero, Choose(nonzero, Or(Load(M68000NativeConstants.NotZero), corrected), Load(M68000NativeConstants.NotZero)));
            Dynarec.Value carry = Choose(nonzero, Const(M68000Constants.CarryFlag), Const(0));
            Store(M68000NativeConstants.Carry, carry);
            Store(M68000NativeConstants.Extend, carry);
            Store(M68000NativeConstants.Negative, Choose(nonzero, corrected, Const(0)));
        }
        private bool TryEmitDecimal()
        {
            switch (_descriptor.Operation)
            {
                case M68000Metadata.Operation.Abcd: EmitDecimal(subtract: false); return true;
                case M68000Metadata.Operation.Sbcd: EmitDecimal(subtract: true); return true;
                case M68000Metadata.Operation.Nbcd: EmitNegateDecimal(); return true;
                default: return false;
            }
        }
    }
}
