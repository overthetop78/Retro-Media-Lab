using Sh2InstructionSet = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2InstructionSet;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh2CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2CompilationConstants;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Enums.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed partial class Sh2NativeInstructionEmitter
{
    internal static readonly Dynarec.TranslationIdentity FrontendIdentity = new(
        new Guid(Sh2CompilationConstants.FrontendId), Sh2CompilationConstants.FrontendRevision,
        Sh2CompilationConstants.StateRevision, Sh2CompilationConstants.HelperRevision);
    private readonly Dynarec.RegionBuilder _b;
    private readonly Dynarec.TranslationLocation _key;
    private readonly ushort _opcode;
    private readonly InstructionKind _kind;
    private readonly int _entry;
    private readonly int _registerAccess;
    private readonly Stack<int> _joins = new();
    private bool _ended;

    internal Sh2NativeInstructionEmitter(Sh2State.NativeScalarLayout layout, Dynarec.TranslationLocation key)
    {
        _key = key;
        _opcode = (ushort)(key.Mode >> Sh2CompilationConstants.PointBits);
        _kind = Sh2InstructionSet.Decode((key.Variant & Sh2CompilationConstants.Sh1Profile) != 0, _opcode);
        var fields = new Dynarec.StateField[(int)Sh2CompilationConstants.Word.Count];
        for (int index = 0; index < fields.Length; index++)
        {
            var word = (Sh2CompilationConstants.Word)index;
            fields[index] = new(index, layout[word],
                word is Sh2CompilationConstants.Word.Mode or Sh2CompilationConstants.Word.Variant
                    ? Dynarec.DataType.I64 : Dynarec.DataType.I32);
        }
        _b = new(FrontendIdentity, key, layout.StateBytes, fields);
        _entry = _b.CreateBlock();
        _b.SelectBlock(_entry);
        _registerAccess = _b.AddMemoryAccess(new(Sh2CompilationConstants.RegisterSpace,
            sizeof(uint), sizeof(uint), false, false,
            (int)Sh2CompilationConstants.Helper.ReadRegister, (int)Sh2CompilationConstants.Helper.WriteRegister));
        _b.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None, Dynarec.Value.None,
            Dynarec.Value.None, immediate: Sh2CompilationConstants.BodyBudget, auxiliary: Destination(false));
    }
    private int Rn => (_opcode >> 8) & (Sh2CompilationConstants.RegisterCount - 1);
    private int Rm => (_opcode >> 4) & (Sh2CompilationConstants.RegisterCount - 1);
    private Dynarec.Value U(uint value) => _b.Constant(Dynarec.DataType.I32, value);
    private Dynarec.Value Constant(ulong value) => _b.Constant(Dynarec.DataType.I64, value);
    private Dynarec.Value EmitBinary(Dynarec.IrOp op, Dynarec.Value first, Dynarec.Value second, Dynarec.DataType type)
        => _b.Emit(op, type, first, second);
    private Dynarec.Value Unary(Dynarec.IrOp op, Dynarec.Value value, Dynarec.DataType type)
        => _b.Emit(op, type, value);
    private Dynarec.Value Choose(Dynarec.Value condition, Dynarec.Value taken, Dynarec.Value other)
        => _b.Emit(Dynarec.IrOp.Select, taken.Type, condition, taken, other);
    private Dynarec.Value Binary(Dynarec.IrOp op, Dynarec.Value first, Dynarec.Value second)
        => EmitBinary(op, first, second, Dynarec.DataType.I32);
    private Dynarec.Value Add(Dynarec.Value first, Dynarec.Value second) => Binary(Dynarec.IrOp.Add, first, second);
    private Dynarec.Value Sub(Dynarec.Value first, Dynarec.Value second) => Binary(Dynarec.IrOp.Subtract, first, second);
    private Dynarec.Value And(Dynarec.Value first, uint mask) => Binary(Dynarec.IrOp.And, first, U(mask));
    private Dynarec.Value Or(Dynarec.Value first, Dynarec.Value second) => Binary(Dynarec.IrOp.Or, first, second);
    private Dynarec.Value Xor(Dynarec.Value first, Dynarec.Value second) => Binary(Dynarec.IrOp.Xor, first, second);
    private Dynarec.Value Equal(Dynarec.Value first, uint value) => Binary(Dynarec.IrOp.Equal, first, U(value));
    private Dynarec.Value NonZero(Dynarec.Value value) => Binary(Dynarec.IrOp.LessUnsigned, U(0), value);
    private Dynarec.Value Not(Dynarec.Value value) => Unary(Dynarec.IrOp.Not, value, Dynarec.DataType.I32);
    private Dynarec.Value Shl(Dynarec.Value value, uint count) => Binary(Dynarec.IrOp.ShiftLeft, value, U(count));
    private Dynarec.Value Shr(Dynarec.Value value, uint count) => Binary(Dynarec.IrOp.ShiftRight, value, U(count));
    private Dynarec.Value Load(Sh2CompilationConstants.Word field)
        => _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I32, auxiliary: (int)field);
    private void Store(Sh2CompilationConstants.Word field, Dynarec.Value value)
        => _b.Effect(Dynarec.IrOp.StoreState, value, Dynarec.Value.None, Dynarec.Value.None, auxiliary: (int)field);
    private Dynarec.Value LoadWide(Sh2CompilationConstants.Word field)
        => _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I64, auxiliary: (int)field);
    private Dynarec.Value Register(int index)
    {
        int before = _b.AddExit(_key, [], false);
        return _b.Emit(Dynarec.IrOp.LoadMemory, Dynarec.DataType.I32,
            Constant(checked((ulong)index * sizeof(uint))), immediate: (ulong)before,
            high: (ulong)_b.AddExit(_key, [], true), auxiliary: _registerAccess);
    }
    private void Register(int index, Dynarec.Value value)
    {
        int before = _b.AddExit(_key, [], false);
        _b.Effect(Dynarec.IrOp.StoreMemory, Constant(checked((ulong)index * sizeof(uint))),
            value, Dynarec.Value.None, immediate: (ulong)before,
            high: (ulong)_b.AddExit(_key, [], true), auxiliary: _registerAccess);
    }
    private Dynarec.Value StatusBit(int bit) => And(Shr(Load(Sh2CompilationConstants.Word.Status), (uint)bit), 1);
    private void StatusBit(int bit, Dynarec.Value value)
        => Store(Sh2CompilationConstants.Word.Status, Or(And(Load(Sh2CompilationConstants.Word.Status), ~(1u << bit)), Shl(And(value, 1), (uint)bit)));
    private Dynarec.Value T => StatusBit(0);
    private void SetT(Dynarec.Value value) => StatusBit(0, value);
    private Dynarec.Value Pc => Load(Sh2CompilationConstants.Word.ProgramCounter);
    private void Charge(Dynarec.Value cycles) => Store(Sh2CompilationConstants.Word.Cycles, Add(Load(Sh2CompilationConstants.Word.Cycles), cycles));
    private void Charge(uint cycles) => Charge(U(cycles));
    private int Destination(bool committed = true)
        => _b.AddExit(new(0, 0, 0, 0), [], committed,
        [
            new(Dynarec.LocationField.Pc, Unary(Dynarec.IrOp.ZeroExtend,
                Load(Sh2CompilationConstants.Word.FetchAddress), Dynarec.DataType.I64)),
            new(Dynarec.LocationField.Mode, LoadWide(Sh2CompilationConstants.Word.Mode)),
            new(Dynarec.LocationField.Variant, LoadWide(Sh2CompilationConstants.Word.Variant))
        ]);
    private void BeginIf(Dynarec.Value condition)
    {
        int taken = _b.CreateBlock();
        int other = _b.CreateBlock();
        _b.Branch(condition, taken, other);
        _joins.Push(other);
        _b.SelectBlock(taken);
        _ended = false;
    }
    private void EndIf()
    {
        int other = _joins.Pop();
        if (!_ended) _b.Jump(other);
        _b.SelectBlock(other);
        _ended = false;
    }
    private void FinishBody()
    {
        _b.Effect(Dynarec.IrOp.ChargeCycles, Dynarec.Value.None, Dynarec.Value.None,
            Dynarec.Value.None, immediate: Sh2CompilationConstants.BodyBudget);
        _b.Exit(Dynarec.ExitReason.Stop, Destination());
        _ended = true;
    }
    private void Complete()
    {
        Store(Sh2CompilationConstants.Word.Point, U((uint)Sh2CompilationConstants.Point.Complete));
        Store(Sh2CompilationConstants.Word.Mode, Constant((ulong)Sh2CompilationConstants.Point.Complete | ((ulong)_opcode << Sh2CompilationConstants.PointBits)));
        Store(Sh2CompilationConstants.Word.Variant, Unary(Dynarec.IrOp.ZeroExtend, Load(Sh2CompilationConstants.Word.Profile), Dynarec.DataType.I64));
        FinishBody();
    }
    private void Sequential(uint cycles = 1)
    {
        Store(Sh2CompilationConstants.Word.ProgramCounter, Add(Pc, U(sizeof(ushort))));
        Charge(cycles);
        Complete();
    }
}
