using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2GenericJitConstants;
using K = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private readonly J.Builder _b;
        private readonly PortableStateLayout _layout;
        private readonly J.Key _key;
        private readonly ushort _opcode;
        private readonly K _kind;
        internal PortableInstructionEmitter(PortableStateLayout layout, J.Key key)
        {
            _layout = layout;
            _key = key;
            _opcode = (ushort)(key.Mode >> N.PointBits);
            _kind = Sh2GenericInstructionSet.Decode(_opcode);
            _b = new J.Builder(key, layout.StateBytes, floatingStatusObservable: false);
            _b.Checkpoint(key.Pc, 0);
        }
        private int Rn => (_opcode >> 8) & (N.RegisterCount - 1);
        private int Rm => (_opcode >> 4) & (N.RegisterCount - 1);
        private J.Value U(uint value) => _b.Constant(value);
        private J.Value Binary(J.IrOp op, J.Value first, J.Value second)
            => _b.Binary(op, first, second, J.IrType.I32);
        private J.Value Add(J.Value first, J.Value second) => Binary(J.IrOp.Add, first, second);
        private J.Value Sub(J.Value first, J.Value second) => Binary(J.IrOp.Subtract, first, second);
        private J.Value And(J.Value value, uint mask) => Binary(J.IrOp.And, value, U(mask));
        private J.Value Or(J.Value first, J.Value second) => Binary(J.IrOp.Or, first, second);
        private J.Value Xor(J.Value first, J.Value second) => Binary(J.IrOp.Xor, first, second);
        private J.Value Equal(J.Value value, uint other) => Binary(J.IrOp.Equal, value, U(other));
        private J.Value NonZero(J.Value value) => Binary(J.IrOp.LessUnsigned, U(0), value);
        private J.Value Not(J.Value value) => _b.Unary(J.IrOp.Not, value, J.IrType.I32);
        private J.Value Shl(J.Value value, uint count) => Binary(J.IrOp.ShiftLeft, value, U(count));
        private J.Value Shr(J.Value value, uint count) => Binary(J.IrOp.ShiftRight, value, U(count));
        private J.Value Load(N.Word field) => _b.LoadState(_layout[field], J.IrType.I32);
        private void Store(N.Word field, J.Value value) => _b.StoreState(_layout[field], value);
        private J.Value Accumulator => _b.LoadState(_layout[N.Word.Accumulator], J.IrType.I64);
        private void StoreAccumulator(J.Value value) => _b.StoreState(_layout[N.Word.Accumulator], value);
        private J.Value Low32(J.Value value) => _b.Unary(J.IrOp.Truncate, value, J.IrType.I32);
        private J.Value Wide(J.Value value, bool signed)
            => _b.Unary(signed ? J.IrOp.SignExtend : J.IrOp.ZeroExtend, value, J.IrType.I64);
        private J.Value AccumulatorLow => Low32(Accumulator);
        private J.Value AccumulatorHigh => Low32(_b.Binary(J.IrOp.ShiftRight, Accumulator, U(N.RegisterBits), J.IrType.I64));
        private void StoreAccumulatorParts(J.Value high, J.Value low)
            => StoreAccumulator(_b.Binary(J.IrOp.Or,
                _b.Binary(J.IrOp.ShiftLeft, Wide(high, false), U(N.RegisterBits), J.IrType.I64),
                Wide(low, false), J.IrType.I64));
        private static J.Access RegisterAccess => new(N.RegisterSpace, sizeof(uint), sizeof(uint), J.ByteOrder.Little, false);
        private J.Value Register(int index)
            => _b.Read(_b.Constant(checked((ulong)index * sizeof(uint))), J.IrType.I32, RegisterAccess);
        private void Register(int index, J.Value value)
            => _b.Write(_b.Constant(checked((ulong)index * sizeof(uint))), value, RegisterAccess);
        private J.Value StatusBit(int bit) => And(Shr(Load(N.Word.Status), (uint)bit), 1);
        private void StatusBit(int bit, J.Value value)
            => Store(N.Word.Status, Or(And(Load(N.Word.Status), ~(1u << bit)), Shl(And(value, 1), (uint)bit)));
        private J.Value T => StatusBit(0);
        private void SetT(J.Value value) => StatusBit(0, value);
        private J.Value Pc => Load(N.Word.ProgramCounter);
        private J.Value CallValue(N.Helper helper, params J.Value[] arguments)
            => _b.Call((int)helper, J.IrType.I32, arguments);
        private void Call(N.Helper helper, params J.Value[] arguments)
            => _b.Call((int)helper, null, arguments);
        private void Charge(uint clocks) => Call(N.Helper.Charge, U(clocks));
        private J.Destination Destination()
            => new(_b.Unary(J.IrOp.ZeroExtend, Load(N.Word.FetchAddress), J.IrType.I64),
                _b.LoadState(_layout[N.Word.Mode], J.IrType.I64),
                _b.LoadState(_layout[N.Word.Variant], J.IrType.I64));
        private void Complete()
        {
            Store(N.Word.Point, U((uint)N.Point.Complete));
            _b.StoreState(_layout[N.Word.Mode], _b.Constant((ulong)N.Point.Complete | ((ulong)_opcode << N.PointBits)));
            _b.Guard(U(1), Destination(), J.Exit.Stopped, 0);
        }
        private void RejectDelaySlot()
        {
            _b.BeginIf(Equal(Load(N.Word.Branch), N.ImmediateBranch));
            Call(N.Helper.IllegalSlot);
            Complete();
            _b.EndIf();
        }
    }
}
