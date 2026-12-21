using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using SspConstants = RetroMediaLab.Chips.Controllers.Sega.SVP.Modules.Samsung.SSP1601.Ssp1601DynarecConstants;

namespace RetroMediaLab.Chips.Controllers.Sega.SVP.Modules.Samsung.SSP1601;

internal sealed partial class Ssp1601InstructionEmitter
{
    internal static readonly Dynarec.TranslationIdentity FrontendIdentity = new(
        new Guid(SspConstants.FrontendId), SspConstants.Revision,
        SspConstants.Revision, SspConstants.Revision);

    private readonly Dynarec.RegionBuilder _b;
    private readonly int _entry;
    private static readonly Dynarec.StateField[] Fields = CreateFields();
    private readonly Dynarec.TranslationLocation _key;
    private readonly Stack<int> _joins = new();
    private readonly int _ramWord;
    private bool _terminated;

    private static Dynarec.StateField[] CreateFields()
    {
        var fields = new List<Dynarec.StateField>();
        for (int register = 0; register < 8; register++)
            fields.Add(new(fields.Count,
                SspConstants.GeneralBase + register * SspConstants.RegisterBytes,
                Dynarec.DataType.I32));
        for (int word = 0; word < 2; word++)
            fields.Add(new(fields.Count, SspConstants.PointerBase + word * sizeof(uint),
                Dynarec.DataType.I32));
        for (int word = 0; word < SspConstants.StackWords; word++)
            fields.Add(new(fields.Count, SspConstants.StackBase + word * sizeof(ushort), Dynarec.DataType.I16));
        fields.Add(new(fields.Count, SspConstants.RawPcOffset, Dynarec.DataType.I32));
        return fields.ToArray();
    }

    private static int Field(int offset, Dynarec.DataType type)
    {
        for (int index = 0; index < Fields.Length; index++)
            if (Fields[index].Offset == offset && Fields[index].Type == type) return index;
        throw new InvalidOperationException(SspConstants.StateError);
    }

    private Dynarec.Value LoadState(int offset, Dynarec.DataType type)
        => _b.Emit(Dynarec.IrOp.LoadState, type, auxiliary: Field(offset, type));

    private void StoreState(int offset, Dynarec.Value value)
        => _b.Effect(Dynarec.IrOp.StoreState, value, Dynarec.Value.None,
            Dynarec.Value.None, auxiliary: Field(offset, value.Type));

    private Dynarec.Value Unary(Dynarec.IrOp operation, Dynarec.Value value,
        Dynarec.DataType type) => _b.Emit(operation, type, value);

    private Dynarec.Value Select(Dynarec.Value condition, Dynarec.Value taken,
        Dynarec.Value notTaken)
        => _b.Emit(Dynarec.IrOp.Select, taken.Type, condition, taken, notTaken);

    internal Ssp1601InstructionEmitter(Dynarec.TranslationLocation key)
    {
        _key = key;
        _b = new(FrontendIdentity, key, SspConstants.StateBytes, Fields);
        _entry = _b.CreateBlock();
        _b.SelectBlock(_entry);
        _ramWord = _b.AddMemoryAccess(new(SspConstants.InternalRamSpace,
            sizeof(ushort), sizeof(ushort), false, false,
            (int)SspConstants.Helper.ReadRam, (int)SspConstants.Helper.WriteRam));
    }

    private int Snapshot(bool committed)
        => _b.AddExit(new(_key.Pc, _key.Mode, _key.Variant, _key.MemoryView), [], committed,
            [new(Dynarec.LocationField.Pc, Unary(Dynarec.IrOp.ZeroExtend, Word(Pc), Dynarec.DataType.I64))]);

    private void BeginIf(Dynarec.Value condition)
    {
        int taken = _b.CreateBlock();
        int join = _b.CreateBlock();
        _b.Branch(condition, taken, join);
        _b.SelectBlock(taken);
        _joins.Push(join);
    }

    private void EndIf()
    {
        int join = _joins.Pop();
        _b.Jump(join);
        _b.SelectBlock(join);
    }

    private Dynarec.Value Service(SspConstants.Helper helper, Dynarec.DataType? type,
        ReadOnlySpan<Dynarec.Value> arguments)
    {
        int before = _b.AddExit(_key, [], false);
        int after = _b.AddExit(_key, [], true);
        Dynarec.Value result = _b.Call((int)helper, arguments, type, before, out int site);
        _b.SetCallSuccessExit(site, after);
        return result;
    }

    private Dynarec.Value U(uint value) => _b.Constant(Dynarec.DataType.I32, value);
    private Dynarec.Value B(Dynarec.IrOp operation, Dynarec.Value left, Dynarec.Value right)
        => _b.Emit(operation, Dynarec.DataType.I32, left, right);
    private Dynarec.Value And(Dynarec.Value value, uint mask) => B(Dynarec.IrOp.And, value, U(mask));
    private Dynarec.Value Shl(Dynarec.Value value, uint count) => B(Dynarec.IrOp.ShiftLeft, value, U(count));
    private Dynarec.Value Shr(Dynarec.Value value, uint count) => B(Dynarec.IrOp.ShiftRight, value, U(count));
    private Dynarec.Value Eq(Dynarec.Value left, Dynarec.Value right) => B(Dynarec.IrOp.Equal, left, right);
    private Dynarec.Value Word(Dynarec.Value value) => And(value, SspConstants.WordMask);
    private Dynarec.Value General(int register)
        => LoadState(SspConstants.GeneralBase + register * SspConstants.RegisterBytes, Dynarec.DataType.I32);
    private void General(int register, Dynarec.Value value)
        => StoreState(SspConstants.GeneralBase + register * SspConstants.RegisterBytes, value);
    private Dynarec.Value High(int register) => Shr(General(register), SspConstants.HighShift);
    private void High(int register, Dynarec.Value value)
        => General(register, B(Dynarec.IrOp.Or, And(General(register), SspConstants.WordMask), Shl(value, SspConstants.HighShift)));
    private Dynarec.Value Status => High(4);
    private Dynarec.Value Pc => LoadState(SspConstants.RawPcOffset, Dynarec.DataType.I32);
    private void PcWrite(Dynarec.Value value) => StoreState(SspConstants.RawPcOffset, Word(value));
    private void AdvancePc() => StoreState(SspConstants.RawPcOffset, B(Dynarec.IrOp.Add, Pc, U(1)));

    private Dynarec.Value Pointer(int index)
    {
        int offset = SspConstants.PointerBase + (index & ~3);
        uint shift = (uint)((index & 3) * 8);
        return And(Shr(LoadState(offset, Dynarec.DataType.I32), shift), SspConstants.ByteMask);
    }

    private void Pointer(int index, Dynarec.Value value)
    {
        int offset = SspConstants.PointerBase + (index & ~3);
        uint shift = (uint)((index & 3) * 8);
        Dynarec.Value old = LoadState(offset, Dynarec.DataType.I32);
        StoreState(offset, B(Dynarec.IrOp.Or, And(old, ~(SspConstants.ByteMask << (int)shift)),
            Shl(And(value, SspConstants.ByteMask), shift)));
    }

    private Dynarec.Value SignedHigh(int register)
        => B(Dynarec.IrOp.ShiftArithmetic, General(register), U(SspConstants.HighShift));

    private Dynarec.Value Product()
    {
        Dynarec.Value value = Shl(B(Dynarec.IrOp.Multiply, SignedHigh(1), SignedHigh(2)), 1);
        General(7, value);
        return value;
    }

    private Dynarec.Value CallValue(SspConstants.Helper helper, params Dynarec.Value[] values)
        => Service(helper, Dynarec.DataType.I32, values);
    private void Call(SspConstants.Helper helper, params Dynarec.Value[] values)
        => Service(helper, null, values);

    private Dynarec.Value PopStackValue()
    {
        Dynarec.Value pointer = Word(B(Dynarec.IrOp.Subtract, High(5), U(1)));
        pointer = Select(B(Dynarec.IrOp.LessSigned,
            B(Dynarec.IrOp.ShiftLeft, pointer, U(SspConstants.HighShift)), U(0)),
            U(SspConstants.StackWords - 1), pointer);
        int direct = _b.CreateBlock(), invalid = _b.CreateBlock(), done = _b.CreateBlock();
        _b.Branch(B(Dynarec.IrOp.LessUnsigned, pointer, U(SspConstants.StackWords)), direct, invalid);
        _b.SelectBlock(direct);
        High(5, pointer);
        Dynarec.Value result = U(0);
        for (int index = 0; index < SspConstants.StackWords; index++)
        {
            Dynarec.Value word = Unary(Dynarec.IrOp.ZeroExtend,
                LoadState(SspConstants.StackBase + index * sizeof(ushort), Dynarec.DataType.I16), Dynarec.DataType.I32);
            result = Select(Eq(pointer, U(checked((uint)index))), word, result);
        }
        _b.Jump(done);
        _b.SelectBlock(invalid);
        // Preserve the original pointer update and exception for an invalid context.
        Dynarec.Value failed = CallValue(SspConstants.Helper.StackRead);
        _b.Jump(done);
        _b.SelectBlock(done);
        return _b.Phi(Dynarec.DataType.I32, [new(direct, result), new(invalid, failed)]);
    }

    private void PushStackValue(Dynarec.Value value)
    {
        Dynarec.Value pointer = High(5);
        pointer = Select(B(Dynarec.IrOp.LessUnsigned, pointer, U(SspConstants.StackWords)), pointer, U(0));
        High(5, B(Dynarec.IrOp.Add, pointer, U(1)));
        Dynarec.Value word = Unary(Dynarec.IrOp.Truncate, Word(value), Dynarec.DataType.I16);
        for (int index = 0; index < SspConstants.StackWords; index++)
        {
            BeginIf(Eq(pointer, U(checked((uint)index))));
            StoreState(SspConstants.StackBase + index * sizeof(ushort), word);
            EndIf();
        }
    }

    private Dynarec.Value ReadRegister(int register)
    {
        if (register <= 4) return High(register);
        switch (register)
        {
            case 5: return PopStackValue();
            case 6: return Pc;
            case 7: return Shr(Product(), SspConstants.HighShift);
            case 15:
            {
                Dynarec.Value previous = Word(B(Dynarec.IrOp.Subtract, Pc, U(1)));
                Dynarec.Value opcode = CallValue(SspConstants.Helper.ProgramRead, previous);
                Call(SspConstants.Helper.AccumulatorLowRead, opcode);
                return Word(General(3));
            }
            default: return CallValue(SspConstants.Helper.ExternalRead, U((uint)register));
        }
    }

    private void WriteRegister(int register, Dynarec.Value value)
    {
        switch (register)
        {
            case 1: case 2: case 3: case 4:
                High(register, value);
                break;
            case 5:
                PushStackValue(value);
                break;
            case 6:
                PcWrite(value);
                break;
            case 15:
                General(3, B(Dynarec.IrOp.Or, And(General(3), ~SspConstants.WordMask), Word(value)));
                break;
            default:
                if (register >= 8) Call(SspConstants.Helper.ExternalWrite, U((uint)register), value);
                break;
        }
    }

    private void Flags(Dynarec.Value value, bool clearCarryOverflow)
    {
        uint mask = clearCarryOverflow ? SspConstants.FlagL | SspConstants.FlagZ | SspConstants.FlagV | SspConstants.FlagN : SspConstants.FlagZ | SspConstants.FlagN;
        Dynarec.Value nz = Select(Eq(value, U(0)), U(SspConstants.FlagZ), And(Shr(value, SspConstants.HighShift), SspConstants.FlagN));
        High(4, B(Dynarec.IrOp.Or, And(Status, ~mask), nz));
    }

    private Dynarec.Value Condition(int instruction)
        => (instruction & 0xF0) switch
        {
            0 => U(1),
            0x50 => Eq(And(B(Dynarec.IrOp.Xor, Status, U(unchecked((uint)instruction << 5))), SspConstants.FlagZ), U(0)),
            0x70 => Eq(And(B(Dynarec.IrOp.Xor, Status, U(unchecked((uint)instruction << 7))), SspConstants.FlagN), U(0)),
            _ => U(0)
        };

    private void Arithmetic(int operation, Dynarec.Value operand)
    {
        Dynarec.Value accumulator = General(3);
        Dynarec.Value result = operation switch
        {
            0x10 or 0x30 => B(Dynarec.IrOp.Subtract, accumulator, operand),
            0x40 => B(Dynarec.IrOp.Add, accumulator, operand),
            0x50 => B(Dynarec.IrOp.And, accumulator, operand),
            0x60 => B(Dynarec.IrOp.Or, accumulator, operand),
            0x70 => B(Dynarec.IrOp.Xor, accumulator, operand),
            _ => throw new InvalidOperationException(SspConstants.StateError)
        };
        if (operation != 0x30) General(3, result);
        Flags(result, operation is 0x10 or 0x30 or 0x40);
    }
}
