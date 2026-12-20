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
        private void EmitNegate(bool extend)
        {
            int bits = _descriptor.HandlerWidth;
            OperandLocation destination = ResolveOperand(_descriptor.First, bits);
            Dynarec.Value raw = destination.IsRegister ? Read(destination.Register) : ReadOperand(destination, bits);
            Dynarec.Value wide = Sub(Const(0), M68000Arithmetic.Truncate(_b, raw, bits));
            if (extend) wide = Sub(wide, And(ShiftRight(Load(M68000NativeConstants.Extend), M68000Constants.CarryShift), 1));
            M68000Arithmetic.Result result = ArithmeticResult(raw, Const(0), bits, subtract: true, extend: extend);
            Dynarec.Value overflow = Binary(Dynarec.IrOp.And, raw, wide);
            if (bits != M68000Constants.ByteBits) overflow = ShiftRight(overflow, checked((uint)(bits - M68000Constants.ByteBits)));
            M68000Arithmetic.Flags flags = new(result.Flags.Negative, result.Flags.NotZero, overflow, result.Flags.Carry);
            WriteFlags(flags, extend: true);
            WriteOperand(destination, result.Value, bits);
        }

        private void EmitComplement()
        {
            int bits = _descriptor.HandlerWidth;
            OperandLocation destination = ResolveOperand(_descriptor.First, bits);
            Dynarec.Value value = ReadOperand(destination, bits);
            Dynarec.Value result = M68000Arithmetic.Truncate(_b, Not(value), bits);
            WriteOperand(destination, result, bits);
            WriteFlags(M68000Arithmetic.Logical(_b, result, bits).Flags, extend: false);
        }

        private void EmitClear()
        {
            int bits = _descriptor.HandlerWidth;
            OperandLocation destination = ResolveOperand(_descriptor.First, bits);
            WriteOperand(destination, Const(0), bits);
            WriteFlags(M68000Arithmetic.Logical(_b, Const(0), bits).Flags, extend: false);
        }

        private void EmitTestAndSet()
        {
            OperandLocation destination = ResolveOperand(_descriptor.First, M68000Constants.ByteBits);
            Dynarec.Value raw = destination.IsRegister ? Read(destination.Register) : ReadOperand(destination, M68000Constants.ByteBits);
            WriteFlags(new M68000Arithmetic.Flags(raw, And(raw, M68000Constants.ByteMask), Const(0), Const(0)), extend: false);
            if (destination.IsRegister)
                Write(destination.Register, Or(Read(destination.Register), Const(M68000Constants.NegativeFlag)));
            else Call(M68000NativeConstants.Helper.TasWrite, destination.Address, Or(raw, Const(M68000Constants.NegativeFlag)));
        }

        private void EmitSwap()
        {
            RegisterReference destination = DataY;
            Dynarec.Value value = Read(destination);
            Dynarec.Value result = Or(ShiftRight(value, M68000Constants.WordBits), ShiftLeft(value, M68000Constants.WordBits));
            Write(destination, result);
            WriteFlags(M68000Arithmetic.Logical(_b, result, M68000Constants.LongBits).Flags, extend: false);
        }

        private void EmitExtend()
        {
            int bits = _descriptor.HandlerWidth;
            RegisterReference destination = DataY;
            Dynarec.Value before = Read(destination);
            Dynarec.Value signed = M68000Arithmetic.SignExtend(_b, before, bits == M68000Constants.WordBits ? M68000Constants.ByteBits : M68000Constants.WordBits);
            Dynarec.Value full = bits == M68000Constants.WordBits ? M68000Arithmetic.MergeRegister(_b, before, signed, M68000Constants.WordBits) : signed;
            Write(destination, full);
            Dynarec.Value negative = ShiftRight(full, checked((uint)(bits - M68000Constants.ByteBits)));
            WriteFlags(new M68000Arithmetic.Flags(negative, M68000Arithmetic.Truncate(_b, full, bits), Const(0), Const(0)), extend: false);
        }

        private void EmitExchange()
        {
            RegisterReference left, right;
            switch (_descriptor.First)
            {
                case M68000Metadata.Form.Dd: left = DataX; right = DataY; break;
                case M68000Metadata.Form.Aa: left = AddressX; right = AddressY; break;
                case M68000Metadata.Form.Da: left = DataX; right = AddressY; break;
                default: throw new InvalidOperationException(M68000NativeConstants.StateError);
            }
            Dynarec.Value saved = Read(left);
            Write(left, Read(right));
            Write(right, saved);
        }

        private bool TryEmitUnary()
        {
            switch (_descriptor.Operation)
            {
                case M68000Metadata.Operation.Clr: EmitClear(); return true;
                case M68000Metadata.Operation.Neg: EmitNegate(extend: false); return true;
                case M68000Metadata.Operation.Negx: EmitNegate(extend: true); return true;
                case M68000Metadata.Operation.Not: EmitComplement(); return true;
                case M68000Metadata.Operation.Tst:
                    WriteFlags(M68000Arithmetic.Logical(_b, ReadSource(_descriptor.First, _descriptor.HandlerWidth),
                        _descriptor.HandlerWidth).Flags, extend: false); return true;
                case M68000Metadata.Operation.Tas: EmitTestAndSet(); return true;
                case M68000Metadata.Operation.Swap: EmitSwap(); return true;
                case M68000Metadata.Operation.Ext: EmitExtend(); return true;
                case M68000Metadata.Operation.Exg: EmitExchange(); return true;
                default: return false;
            }
        }
    }
}
