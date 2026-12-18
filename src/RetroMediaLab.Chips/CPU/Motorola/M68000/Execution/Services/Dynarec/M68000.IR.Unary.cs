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
        private void EmitNegate(bool extend)
        {
            int bits = _descriptor.HandlerWidth;
            OperandLocation destination = ResolveOperand(_descriptor.First, bits);
            J.Value raw = destination.IsRegister ? Read(destination.Register) : ReadOperand(destination, bits);
            J.Value wide = Sub(Const(0), A.Truncate(_b, raw, bits));
            if (extend) wide = Sub(wide, And(ShiftRight(Load(N.Extend), C.CarryShift), 1));
            A.Result result = ArithmeticResult(raw, Const(0), bits, subtract: true, extend: extend);
            J.Value overflow = Binary(J.IrOp.And, raw, wide);
            if (bits != C.ByteBits) overflow = ShiftRight(overflow, checked((uint)(bits - C.ByteBits)));
            A.Flags flags = new(result.Flags.Negative, result.Flags.NotZero, overflow, result.Flags.Carry);
            WriteFlags(flags, extend: true);
            WriteOperand(destination, result.Value, bits);
        }

        private void EmitComplement()
        {
            int bits = _descriptor.HandlerWidth;
            OperandLocation destination = ResolveOperand(_descriptor.First, bits);
            J.Value value = ReadOperand(destination, bits);
            J.Value result = A.Truncate(_b, Not(value), bits);
            WriteOperand(destination, result, bits);
            WriteFlags(A.Logical(_b, result, bits).Flags, extend: false);
        }

        private void EmitClear()
        {
            int bits = _descriptor.HandlerWidth;
            OperandLocation destination = ResolveOperand(_descriptor.First, bits);
            WriteOperand(destination, Const(0), bits);
            WriteFlags(A.Logical(_b, Const(0), bits).Flags, extend: false);
        }

        private void EmitTestAndSet()
        {
            OperandLocation destination = ResolveOperand(_descriptor.First, C.ByteBits);
            J.Value raw = destination.IsRegister ? Read(destination.Register) : ReadOperand(destination, C.ByteBits);
            WriteFlags(new A.Flags(raw, And(raw, C.ByteMask), Const(0), Const(0)), extend: false);
            if (destination.IsRegister)
                Write(destination.Register, Or(Read(destination.Register), Const(C.NegativeFlag)));
            else Call(N.Helper.TasWrite, destination.Address, Or(raw, Const(C.NegativeFlag)));
        }

        private void EmitSwap()
        {
            RegisterReference destination = DataY;
            J.Value value = Read(destination);
            J.Value result = Or(ShiftRight(value, C.WordBits), ShiftLeft(value, C.WordBits));
            Write(destination, result);
            WriteFlags(A.Logical(_b, result, C.LongBits).Flags, extend: false);
        }

        private void EmitExtend()
        {
            int bits = _descriptor.HandlerWidth;
            RegisterReference destination = DataY;
            J.Value before = Read(destination);
            J.Value signed = A.SignExtend(_b, before, bits == C.WordBits ? C.ByteBits : C.WordBits);
            J.Value full = bits == C.WordBits ? A.MergeRegister(_b, before, signed, C.WordBits) : signed;
            Write(destination, full);
            J.Value negative = ShiftRight(full, checked((uint)(bits - C.ByteBits)));
            WriteFlags(new A.Flags(negative, A.Truncate(_b, full, bits), Const(0), Const(0)), extend: false);
        }

        private void EmitExchange()
        {
            RegisterReference left, right;
            switch (_descriptor.First)
            {
                case M.Form.Dd: left = DataX; right = DataY; break;
                case M.Form.Aa: left = AddressX; right = AddressY; break;
                case M.Form.Da: left = DataX; right = AddressY; break;
                default: throw new InvalidOperationException(N.StateError);
            }
            J.Value saved = Read(left);
            Write(left, Read(right));
            Write(right, saved);
        }

        private bool TryEmitUnary()
        {
            switch (_descriptor.Operation)
            {
                case M.Operation.Clr: EmitClear(); return true;
                case M.Operation.Neg: EmitNegate(extend: false); return true;
                case M.Operation.Negx: EmitNegate(extend: true); return true;
                case M.Operation.Not: EmitComplement(); return true;
                case M.Operation.Tst:
                    WriteFlags(A.Logical(_b, ReadSource(_descriptor.First, _descriptor.HandlerWidth),
                        _descriptor.HandlerWidth).Flags, extend: false); return true;
                case M.Operation.Tas: EmitTestAndSet(); return true;
                case M.Operation.Swap: EmitSwap(); return true;
                case M.Operation.Ext: EmitExtend(); return true;
                case M.Operation.Exg: EmitExchange(); return true;
                default: return false;
            }
        }
    }
}
