using DynarecApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Sh2GenericJitConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2GenericJitConstants;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private readonly DynarecApi.Builder _b;
        private readonly PortableStateLayout _layout;
        private readonly DynarecApi.Key _key;
        private readonly ushort _opcode;
        private readonly InstructionKind _kind;
        internal PortableInstructionEmitter(PortableStateLayout layout, DynarecApi.Key key)
        {
            _layout = layout;
            _key = key;
            _opcode = (ushort)(key.Mode >> Sh2GenericJitConstants.PointBits);
            _kind = Sh2GenericInstructionSet.Decode(_opcode);
            _b = new DynarecApi.Builder(key, layout.StateBytes, floatingStatusObservable: false);
            _b.Checkpoint(key.Pc, 0);
        }
        private int Rn => (_opcode >> 8) & (Sh2GenericJitConstants.RegisterCount - 1);
        private int Rm => (_opcode >> 4) & (Sh2GenericJitConstants.RegisterCount - 1);
        private DynarecApi.Value U(uint value) => _b.Constant(value);
        private DynarecApi.Value Binary(DynarecApi.IrOp op, DynarecApi.Value first, DynarecApi.Value second)
            => _b.Binary(op, first, second, DynarecApi.IrType.I32);
        private DynarecApi.Value Add(DynarecApi.Value first, DynarecApi.Value second) => Binary(DynarecApi.IrOp.Add, first, second);
        private DynarecApi.Value Sub(DynarecApi.Value first, DynarecApi.Value second) => Binary(DynarecApi.IrOp.Subtract, first, second);
        private DynarecApi.Value And(DynarecApi.Value value, uint mask) => Binary(DynarecApi.IrOp.And, value, U(mask));
        private DynarecApi.Value Or(DynarecApi.Value first, DynarecApi.Value second) => Binary(DynarecApi.IrOp.Or, first, second);
        private DynarecApi.Value Xor(DynarecApi.Value first, DynarecApi.Value second) => Binary(DynarecApi.IrOp.Xor, first, second);
        private DynarecApi.Value Equal(DynarecApi.Value value, uint other) => Binary(DynarecApi.IrOp.Equal, value, U(other));
        private DynarecApi.Value NonZero(DynarecApi.Value value) => Binary(DynarecApi.IrOp.LessUnsigned, U(0), value);
        private DynarecApi.Value Not(DynarecApi.Value value) => _b.Unary(DynarecApi.IrOp.Not, value, DynarecApi.IrType.I32);
        private DynarecApi.Value Shl(DynarecApi.Value value, uint count) => Binary(DynarecApi.IrOp.ShiftLeft, value, U(count));
        private DynarecApi.Value Shr(DynarecApi.Value value, uint count) => Binary(DynarecApi.IrOp.ShiftRight, value, U(count));
        private DynarecApi.Value Load(Sh2GenericJitConstants.Word field) => _b.LoadState(_layout[field], DynarecApi.IrType.I32);
        private void Store(Sh2GenericJitConstants.Word field, DynarecApi.Value value) => _b.StoreState(_layout[field], value);
        private DynarecApi.Value Accumulator => _b.LoadState(_layout[Sh2GenericJitConstants.Word.Accumulator], DynarecApi.IrType.I64);
        private void StoreAccumulator(DynarecApi.Value value) => _b.StoreState(_layout[Sh2GenericJitConstants.Word.Accumulator], value);
        private DynarecApi.Value Low32(DynarecApi.Value value) => _b.Unary(DynarecApi.IrOp.Truncate, value, DynarecApi.IrType.I32);
        private DynarecApi.Value Wide(DynarecApi.Value value, bool signed)
            => _b.Unary(signed ? DynarecApi.IrOp.SignExtend : DynarecApi.IrOp.ZeroExtend, value, DynarecApi.IrType.I64);
        private DynarecApi.Value AccumulatorLow => Low32(Accumulator);
        private DynarecApi.Value AccumulatorHigh => Low32(_b.Binary(DynarecApi.IrOp.ShiftRight, Accumulator, U(Sh2GenericJitConstants.RegisterBits), DynarecApi.IrType.I64));
        private void StoreAccumulatorParts(DynarecApi.Value high, DynarecApi.Value low)
            => StoreAccumulator(_b.Binary(DynarecApi.IrOp.Or,
                _b.Binary(DynarecApi.IrOp.ShiftLeft, Wide(high, false), U(Sh2GenericJitConstants.RegisterBits), DynarecApi.IrType.I64),
                Wide(low, false), DynarecApi.IrType.I64));
        private static DynarecApi.Access RegisterAccess => new(Sh2GenericJitConstants.RegisterSpace, sizeof(uint), sizeof(uint), DynarecApi.ByteOrder.Little, false);
        private DynarecApi.Value Register(int index)
            => _b.Read(_b.Constant(checked((ulong)index * sizeof(uint))), DynarecApi.IrType.I32, RegisterAccess);
        private void Register(int index, DynarecApi.Value value)
            => _b.Write(_b.Constant(checked((ulong)index * sizeof(uint))), value, RegisterAccess);
        private DynarecApi.Value StatusBit(int bit) => And(Shr(Load(Sh2GenericJitConstants.Word.Status), (uint)bit), 1);
        private void StatusBit(int bit, DynarecApi.Value value)
            => Store(Sh2GenericJitConstants.Word.Status, Or(And(Load(Sh2GenericJitConstants.Word.Status), ~(1u << bit)), Shl(And(value, 1), (uint)bit)));
        private DynarecApi.Value T => StatusBit(0);
        private void SetT(DynarecApi.Value value) => StatusBit(0, value);
        private DynarecApi.Value Pc => Load(Sh2GenericJitConstants.Word.ProgramCounter);
        private DynarecApi.Value CallValue(Sh2GenericJitConstants.Helper helper, params DynarecApi.Value[] arguments)
            => _b.Call((int)helper, DynarecApi.IrType.I32, arguments);
        private void Call(Sh2GenericJitConstants.Helper helper, params DynarecApi.Value[] arguments)
            => _b.Call((int)helper, null, arguments);
        private void Charge(uint clocks) => Call(Sh2GenericJitConstants.Helper.Charge, U(clocks));
        private DynarecApi.Destination Destination()
            => new(_b.Unary(DynarecApi.IrOp.ZeroExtend, Load(Sh2GenericJitConstants.Word.FetchAddress), DynarecApi.IrType.I64),
                _b.LoadState(_layout[Sh2GenericJitConstants.Word.Mode], DynarecApi.IrType.I64),
                _b.LoadState(_layout[Sh2GenericJitConstants.Word.Variant], DynarecApi.IrType.I64));
        private void Complete()
        {
            Store(Sh2GenericJitConstants.Word.Point, U((uint)Sh2GenericJitConstants.Point.Complete));
            _b.StoreState(_layout[Sh2GenericJitConstants.Word.Mode], _b.Constant((ulong)Sh2GenericJitConstants.Point.Complete | ((ulong)_opcode << Sh2GenericJitConstants.PointBits)));
            _b.Guard(U(1), Destination(), DynarecApi.Exit.Stopped, 0);
        }
        private void RejectDelaySlot()
        {
            _b.BeginIf(Equal(Load(Sh2GenericJitConstants.Word.Branch), Sh2GenericJitConstants.ImmediateBranch));
            Call(Sh2GenericJitConstants.Helper.IllegalSlot);
            Complete();
            _b.EndIf();
        }
    }
}
