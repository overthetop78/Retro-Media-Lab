using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000JitConstants;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using M = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000InstructionMetadata;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private J.Value BitMask(J.Value index, int bits)
            => Binary(J.IrOp.ShiftLeft, Const(1), And(index, checked((uint)bits - 1)));
        private J.Value BitIndex(bool immediate)
            => immediate ? And(Immediate16(), C.ByteMask) : Read(DataX);

        private void EmitBitTest(bool immediate, M.Form form, int bits)
        {
            J.Value value, index;
            if (form == M.Form.D)
            {
                value = Read(DataY);
                index = BitIndex(immediate);
            }
            else if (immediate)
            {
                index = BitIndex(immediate: true);
                value = ReadSource(form, bits);
            }
            else
            {
                value = ReadSource(form, bits);
                index = BitIndex(immediate: false);
            }
            Store(N.NotZero, Binary(J.IrOp.And, value, BitMask(index, bits)));
        }

        private J.Value ChangedBit(J.Value value, J.Value mask)
            => _descriptor.Operation switch
            {
                M.Operation.Bchg => Xor(value, mask),
                M.Operation.Bclr => Binary(J.IrOp.And, value, Not(mask)),
                M.Operation.Bset => Or(value, mask),
                _ => throw new InvalidOperationException(N.StateError)
            };

        private void EmitBitChange(bool immediate, M.Form form, int bits)
        {
            if (form == M.Form.D)
            {
                RegisterReference destination = DataY;
                J.Value mask = BitMask(BitIndex(immediate), bits);
                J.Value high = NonZero(And(mask, ~C.WordMask));
                ChargeClocks(_b.Choose(high, Const(2), Const(0)));
                J.Value value = Read(destination);
                Store(N.NotZero, Binary(J.IrOp.And, value, mask));
                Write(destination, ChangedBit(Read(destination), mask));
            }
            else
            {
                J.Value mask = J.Value.None;
                if (immediate) mask = BitMask(BitIndex(immediate: true), bits);
                OperandLocation destination = ResolveOperand(form, bits);
                J.Value value = ReadOperand(destination, bits);
                if (!immediate) mask = BitMask(BitIndex(immediate: false), bits);
                Store(N.NotZero, Binary(J.IrOp.And, value, mask));
                WriteOperand(destination, ChangedBit(value, mask), bits);
            }
        }

        private bool TryEmitBits()
        {
            if (_descriptor.Operation is not (M.Operation.Btst or M.Operation.Bchg or M.Operation.Bclr or M.Operation.Bset))
                return false;
            bool immediate = _descriptor.First == M.Form.S;
            if (!immediate && _descriptor.First != M.Form.R) throw new InvalidOperationException(N.StateError);
            M.Form form = _descriptor.Second;
            int bits = _descriptor.HandlerWidth;
            if (_descriptor.Operation == M.Operation.Btst) EmitBitTest(immediate, form, bits);
            else EmitBitChange(immediate, form, bits);
            return true;
        }
    }
}
