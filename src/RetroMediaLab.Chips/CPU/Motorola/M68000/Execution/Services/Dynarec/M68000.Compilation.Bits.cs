using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000NativeConstants;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using M68000Metadata = RetroMediaLab.Chips.CPU.Motorola.M68000.Execution.M68000InstructionMetadata;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

public sealed partial class Cpu68000<TBus> where TBus : class, ICpu68000Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private Dynarec.Value BitMask(Dynarec.Value index, int bits)
            => Binary(Dynarec.IrOp.ShiftLeft, Const(1), And(index, checked((uint)bits - 1)));
        private Dynarec.Value BitIndex(bool immediate)
            => immediate ? And(Immediate16(), M68000Constants.ByteMask) : Read(DataX);

        private void EmitBitTest(bool immediate, M68000Metadata.Form form, int bits)
        {
            Dynarec.Value value, index;
            if (form == M68000Metadata.Form.D)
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
            Store(M68000NativeConstants.NotZero, Binary(Dynarec.IrOp.And, value, BitMask(index, bits)));
        }

        private Dynarec.Value ChangedBit(Dynarec.Value value, Dynarec.Value mask)
            => _descriptor.Operation switch
            {
                M68000Metadata.Operation.Bchg => Xor(value, mask),
                M68000Metadata.Operation.Bclr => Binary(Dynarec.IrOp.And, value, Not(mask)),
                M68000Metadata.Operation.Bset => Or(value, mask),
                _ => throw new InvalidOperationException(M68000NativeConstants.StateError)
            };

        private void EmitBitChange(bool immediate, M68000Metadata.Form form, int bits)
        {
            if (form == M68000Metadata.Form.D)
            {
                RegisterReference destination = DataY;
                Dynarec.Value mask = BitMask(BitIndex(immediate), bits);
                Dynarec.Value high = NonZero(And(mask, ~M68000Constants.WordMask));
                ChargeClocks(Choose(high, Const(2), Const(0)));
                Dynarec.Value value = Read(destination);
                Store(M68000NativeConstants.NotZero, Binary(Dynarec.IrOp.And, value, mask));
                Write(destination, ChangedBit(Read(destination), mask));
            }
            else
            {
                Dynarec.Value mask = Dynarec.Value.None;
                if (immediate) mask = BitMask(BitIndex(immediate: true), bits);
                OperandLocation destination = ResolveOperand(form, bits);
                Dynarec.Value value = ReadOperand(destination, bits);
                if (!immediate) mask = BitMask(BitIndex(immediate: false), bits);
                Store(M68000NativeConstants.NotZero, Binary(Dynarec.IrOp.And, value, mask));
                WriteOperand(destination, ChangedBit(value, mask), bits);
            }
        }

        private bool TryEmitBits()
        {
            if (_descriptor.Operation is not (M68000Metadata.Operation.Btst or M68000Metadata.Operation.Bchg or M68000Metadata.Operation.Bclr or M68000Metadata.Operation.Bset))
                return false;
            bool immediate = _descriptor.First == M68000Metadata.Form.S;
            if (!immediate && _descriptor.First != M68000Metadata.Form.R) throw new InvalidOperationException(M68000NativeConstants.StateError);
            M68000Metadata.Form form = _descriptor.Second;
            int bits = _descriptor.HandlerWidth;
            if (_descriptor.Operation == M68000Metadata.Operation.Btst) EmitBitTest(immediate, form, bits);
            else EmitBitChange(immediate, form, bits);
            return true;
        }
    }
}
