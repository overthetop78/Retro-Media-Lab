using DynarecApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Sh2JitConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2JitConstants;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed partial class Sh2NativeInstructionEmitter
{
    private readonly DynarecApi.Builder _b;
    private readonly Sh2State.NativeScalarLayout _layout;
    private readonly DynarecApi.Key _key;
    private readonly ushort _opcode;
    private readonly InstructionKind _kind;
    internal Sh2NativeInstructionEmitter(Sh2State.NativeScalarLayout layout, DynarecApi.Key key)
    {
        _layout = layout;
        _key = key;
        _opcode = (ushort)(key.Mode >> Sh2JitConstants.PointBits);
        _kind = Sh2InstructionSet.Decode((key.Variant & Sh2JitConstants.Sh1Profile) != 0, _opcode);
        _b = new DynarecApi.Builder(key, layout.StateBytes, floatingStatusObservable: false);
        _b.Checkpoint(key.Pc, 0);
    }
    private int Rn => (_opcode >> 8) & (Sh2JitConstants.RegisterCount - 1);
    private int Rm => (_opcode >> 4) & (Sh2JitConstants.RegisterCount - 1);
    private DynarecApi.Value U(uint value) => _b.Constant(value);
    private DynarecApi.Value Binary(DynarecApi.IrOp op, DynarecApi.Value first, DynarecApi.Value second)
        => _b.Binary(op, first, second, DynarecApi.IrType.I32);
    private DynarecApi.Value Add(DynarecApi.Value first, DynarecApi.Value second) => Binary(DynarecApi.IrOp.Add, first, second);
    private DynarecApi.Value Sub(DynarecApi.Value first, DynarecApi.Value second) => Binary(DynarecApi.IrOp.Subtract, first, second);
    private DynarecApi.Value And(DynarecApi.Value first, uint mask) => Binary(DynarecApi.IrOp.And, first, U(mask));
    private DynarecApi.Value Or(DynarecApi.Value first, DynarecApi.Value second) => Binary(DynarecApi.IrOp.Or, first, second);
    private DynarecApi.Value Xor(DynarecApi.Value first, DynarecApi.Value second) => Binary(DynarecApi.IrOp.Xor, first, second);
    private DynarecApi.Value Equal(DynarecApi.Value first, uint value) => Binary(DynarecApi.IrOp.Equal, first, U(value));
    private DynarecApi.Value NonZero(DynarecApi.Value value) => Binary(DynarecApi.IrOp.LessUnsigned, U(0), value);
    private DynarecApi.Value Not(DynarecApi.Value value) => _b.Unary(DynarecApi.IrOp.Not, value, DynarecApi.IrType.I32);
    private DynarecApi.Value Shl(DynarecApi.Value value, uint count) => Binary(DynarecApi.IrOp.ShiftLeft, value, U(count));
    private DynarecApi.Value Shr(DynarecApi.Value value, uint count) => Binary(DynarecApi.IrOp.ShiftRight, value, U(count));
    private DynarecApi.Value Load(Sh2JitConstants.Word field) => _b.LoadState(_layout[field], DynarecApi.IrType.I32);
    private void Store(Sh2JitConstants.Word field, DynarecApi.Value value) => _b.StoreState(_layout[field], value);
    private static DynarecApi.Access RegisterAccess => new(Sh2JitConstants.RegisterSpace, sizeof(uint), sizeof(uint), DynarecApi.ByteOrder.Little, false);
    private DynarecApi.Value Register(int index)
        => _b.Read(_b.Constant(checked((ulong)index * sizeof(uint))), DynarecApi.IrType.I32, RegisterAccess);
    private void Register(int index, DynarecApi.Value value)
        => _b.Write(_b.Constant(checked((ulong)index * sizeof(uint))), value, RegisterAccess);
    private DynarecApi.Value StatusBit(int bit) => And(Shr(Load(Sh2JitConstants.Word.Status), (uint)bit), 1);
    private void StatusBit(int bit, DynarecApi.Value value)
        => Store(Sh2JitConstants.Word.Status, Or(And(Load(Sh2JitConstants.Word.Status), ~(1u << bit)), Shl(And(value, 1), (uint)bit)));
    private DynarecApi.Value T => StatusBit(0);
    private void SetT(DynarecApi.Value value) => StatusBit(0, value);
    private DynarecApi.Value Pc => Load(Sh2JitConstants.Word.ProgramCounter);
    private void Charge(DynarecApi.Value cycles) => Store(Sh2JitConstants.Word.Cycles, Add(Load(Sh2JitConstants.Word.Cycles), cycles));
    private void Charge(uint cycles) => Charge(U(cycles));
    private DynarecApi.Destination Destination()
        => new(_b.Unary(DynarecApi.IrOp.ZeroExtend, Load(Sh2JitConstants.Word.FetchAddress), DynarecApi.IrType.I64),
            _b.LoadState(_layout[Sh2JitConstants.Word.Mode], DynarecApi.IrType.I64),
            _b.LoadState(_layout[Sh2JitConstants.Word.Variant], DynarecApi.IrType.I64));
    private void Complete()
    {
        Store(Sh2JitConstants.Word.Point, U((uint)Sh2JitConstants.Point.Complete));
        _b.StoreState(_layout[Sh2JitConstants.Word.Mode], _b.Constant((ulong)Sh2JitConstants.Point.Complete | ((ulong)_opcode << Sh2JitConstants.PointBits)));
        _b.StoreState(_layout[Sh2JitConstants.Word.Variant], _b.Unary(DynarecApi.IrOp.ZeroExtend, Load(Sh2JitConstants.Word.Profile), DynarecApi.IrType.I64));
        _b.Guard(U(1), Destination(), DynarecApi.Exit.Stopped, 0);
    }
    private void Sequential(uint cycles = 1)
    {
        Store(Sh2JitConstants.Word.ProgramCounter, Add(Pc, U(sizeof(ushort))));
        Charge(cycles);
        Complete();
    }
}
