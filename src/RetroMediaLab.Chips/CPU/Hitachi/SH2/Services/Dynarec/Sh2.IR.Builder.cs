using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2JitConstants;
using K = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed partial class Sh2NativeInstructionEmitter
{
    private readonly J.Builder _b;
    private readonly Sh2State.NativeScalarLayout _layout;
    private readonly J.Key _key;
    private readonly ushort _opcode;
    private readonly K _kind;
    internal Sh2NativeInstructionEmitter(Sh2State.NativeScalarLayout layout, J.Key key)
    {
        _layout = layout;
        _key = key;
        _opcode = (ushort)(key.Mode >> N.PointBits);
        _kind = Sh2InstructionSet.Decode((key.Variant & N.Sh1Profile) != 0, _opcode);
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
    private J.Value And(J.Value first, uint mask) => Binary(J.IrOp.And, first, U(mask));
    private J.Value Or(J.Value first, J.Value second) => Binary(J.IrOp.Or, first, second);
    private J.Value Xor(J.Value first, J.Value second) => Binary(J.IrOp.Xor, first, second);
    private J.Value Equal(J.Value first, uint value) => Binary(J.IrOp.Equal, first, U(value));
    private J.Value NonZero(J.Value value) => Binary(J.IrOp.LessUnsigned, U(0), value);
    private J.Value Not(J.Value value) => _b.Unary(J.IrOp.Not, value, J.IrType.I32);
    private J.Value Shl(J.Value value, uint count) => Binary(J.IrOp.ShiftLeft, value, U(count));
    private J.Value Shr(J.Value value, uint count) => Binary(J.IrOp.ShiftRight, value, U(count));
    private J.Value Load(N.Word field) => _b.LoadState(_layout[field], J.IrType.I32);
    private void Store(N.Word field, J.Value value) => _b.StoreState(_layout[field], value);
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
    private void Charge(J.Value cycles) => Store(N.Word.Cycles, Add(Load(N.Word.Cycles), cycles));
    private void Charge(uint cycles) => Charge(U(cycles));
    private J.Destination Destination()
        => new(_b.Unary(J.IrOp.ZeroExtend, Load(N.Word.FetchAddress), J.IrType.I64),
            _b.LoadState(_layout[N.Word.Mode], J.IrType.I64),
            _b.LoadState(_layout[N.Word.Variant], J.IrType.I64));
    private void Complete()
    {
        Store(N.Word.Point, U((uint)N.Point.Complete));
        _b.StoreState(_layout[N.Word.Mode], _b.Constant((ulong)N.Point.Complete | ((ulong)_opcode << N.PointBits)));
        _b.StoreState(_layout[N.Word.Variant], _b.Unary(J.IrOp.ZeroExtend, Load(N.Word.Profile), J.IrType.I64));
        _b.Guard(U(1), Destination(), J.Exit.Stopped, 0);
    }
    private void Sequential(uint cycles = 1)
    {
        Store(N.Word.ProgramCounter, Add(Pc, U(sizeof(ushort))));
        Charge(cycles);
        Complete();
    }
}
