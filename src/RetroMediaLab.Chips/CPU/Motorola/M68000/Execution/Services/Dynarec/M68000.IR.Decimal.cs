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
        private A.Result DecimalResult(J.Value source, J.Value destination, bool subtract)
        {
            J.Value x = And(ShiftRight(Load(N.Extend), C.CarryShift), 1);
            J.Value low = subtract
                ? Sub(Sub(And(destination, 15), And(source, 15)), x)
                : Add(Add(And(source, 15), And(destination, 15)), x);
            J.Value correction = _b.Choose(Binary(J.IrOp.LessUnsigned,
                Const(subtract ? 15u : 9u), low), Const(6), Const(0));
            J.Value uncorrected = subtract
                ? Add(low, Sub(And(destination, 0xf0), And(source, 0xf0)))
                : Add(low, Add(And(source, 0xf0), And(destination, 0xf0)));
            J.Value carry, result, overflow, negative;
            if (subtract)
            {
                J.Value borrow = Binary(J.IrOp.LessUnsigned, Const(C.ByteMask), uncorrected);
                carry = Or(borrow, Binary(J.IrOp.LessUnsigned, uncorrected, correction));
                J.Value adjusted = _b.Choose(borrow, Add(uncorrected, Const(160)), uncorrected);
                result = And(Sub(adjusted, correction), C.ByteMask);
                overflow = Binary(J.IrOp.And, uncorrected, Not(result));
                negative = result;
            }
            else
            {
                J.Value adjusted = Add(uncorrected, correction);
                carry = Binary(J.IrOp.LessUnsigned, Const(159), adjusted);
                J.Value wide = _b.Choose(carry, Sub(adjusted, Const(160)), adjusted);
                overflow = Binary(J.IrOp.And, Not(uncorrected), wide);
                negative = wide;
                result = And(wide, C.ByteMask);
            }
            return new(result, new A.Flags(negative, Or(Load(N.NotZero), result),
                overflow, ShiftLeft(carry, C.CarryShift)));
        }
        private void EmitDecimal(bool subtract)
        {
            if (_descriptor.First == M.Form.Rr)
            {
                RegisterReference destination = DataX;
                J.Value source = Read(DataY);
                J.Value value = Read(destination);
                A.Result result = DecimalResult(source, value, subtract);
                WriteFlags(result.Flags, extend: true);
                WriteSized(destination, result.Value, C.ByteBits);
            }
            else if (_descriptor.First == M.Form.Mm)
            {
                M.Form variant = _descriptor.Second;
                J.Value source = ReadSource(PairStepForm(variant, x: false, decrement: true), C.ByteBits);
                OperandLocation destination = ResolveOperand(PairStepForm(variant, x: true, decrement: true), C.ByteBits, x: true);
                J.Value value = ReadOperand(destination, C.ByteBits);
                A.Result result = DecimalResult(source, value, subtract);
                WriteFlags(result.Flags, extend: true);
                WriteOperand(destination, result.Value, C.ByteBits);
            }
            else throw new InvalidOperationException(N.StateError);
        }
        private void EmitNegateDecimal()
        {
            OperandLocation destination = ResolveOperand(_descriptor.First, C.ByteBits);
            J.Value value = ReadOperand(destination, C.ByteBits);
            J.Value raw = Sub(Sub(Const(0), value), And(ShiftRight(Load(N.Extend), C.CarryShift), 1));
            J.Value nonzero = NonZero(raw);
            J.Value lowZero = Equal(And(Or(raw, value), 15), 0);
            J.Value corrected = _b.Choose(lowZero, Add(And(raw, 0xf0), Const(6)), raw);
            corrected = And(Add(corrected, Const(154)), C.ByteMask);
            Store(N.Overflow, _b.Choose(nonzero, Binary(J.IrOp.And, raw, Not(corrected)), Const(0)));
            if (destination.IsRegister)
            {
                J.Value old = Read(destination.Register);
                Write(destination.Register, _b.Choose(nonzero,
                    A.MergeRegister(_b, old, corrected, C.ByteBits), old));
            }
            else Call(N.Helper.ConditionalWrite8, nonzero, destination.Address, corrected);
            Store(N.NotZero, _b.Choose(nonzero, Or(Load(N.NotZero), corrected), Load(N.NotZero)));
            J.Value carry = _b.Choose(nonzero, Const(C.CarryFlag), Const(0));
            Store(N.Carry, carry);
            Store(N.Extend, carry);
            Store(N.Negative, _b.Choose(nonzero, corrected, Const(0)));
        }
        private bool TryEmitDecimal()
        {
            switch (_descriptor.Operation)
            {
                case M.Operation.Abcd: EmitDecimal(subtract: false); return true;
                case M.Operation.Sbcd: EmitDecimal(subtract: true); return true;
                case M.Operation.Nbcd: EmitNegateDecimal(); return true;
                default: return false;
            }
        }
    }
}
