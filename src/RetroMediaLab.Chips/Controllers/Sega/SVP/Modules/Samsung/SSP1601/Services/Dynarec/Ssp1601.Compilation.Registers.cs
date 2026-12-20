using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using SspConstants = RetroMediaLab.Chips.Controllers.Sega.SVP.Modules.Samsung.SSP1601.Ssp1601DynarecConstants;

namespace RetroMediaLab.Chips.Controllers.Sega.SVP.Modules.Samsung.SSP1601;

internal sealed partial class Ssp1601InstructionEmitter
{
    private readonly JitApi.Builder _b;
    private readonly JitApi.Key _key;

    internal Ssp1601InstructionEmitter(JitApi.Key key)
    {
        _key = key;
        _b = new JitApi.Builder(key, SspConstants.StateBytes, floatingStatusObservable: false);
    }

    private JitApi.Value U(uint value) => _b.Constant(value);
    private JitApi.Value B(JitApi.IrOp operation, JitApi.Value left, JitApi.Value right)
        => _b.Binary(operation, left, right, JitApi.IrType.I32);
    private JitApi.Value And(JitApi.Value value, uint mask) => B(JitApi.IrOp.And, value, U(mask));
    private JitApi.Value Shl(JitApi.Value value, uint count) => B(JitApi.IrOp.ShiftLeft, value, U(count));
    private JitApi.Value Shr(JitApi.Value value, uint count) => B(JitApi.IrOp.ShiftRight, value, U(count));
    private JitApi.Value Eq(JitApi.Value left, JitApi.Value right) => B(JitApi.IrOp.Equal, left, right);
    private JitApi.Value Word(JitApi.Value value) => And(value, SspConstants.WordMask);
    private JitApi.Value General(int register)
        => _b.LoadState(SspConstants.GeneralBase + register * SspConstants.RegisterBytes, JitApi.IrType.I32);
    private void General(int register, JitApi.Value value)
        => _b.StoreState(SspConstants.GeneralBase + register * SspConstants.RegisterBytes, value);
    private JitApi.Value High(int register) => Shr(General(register), SspConstants.HighShift);
    private void High(int register, JitApi.Value value)
        => General(register, B(JitApi.IrOp.Or, And(General(register), SspConstants.WordMask), Shl(value, SspConstants.HighShift)));
    private JitApi.Value Status => High(4);
    private JitApi.Value Pc => _b.LoadState(SspConstants.RawPcOffset, JitApi.IrType.I32);
    private void PcWrite(JitApi.Value value) => _b.StoreState(SspConstants.RawPcOffset, Word(value));
    private void AdvancePc() => _b.StoreState(SspConstants.RawPcOffset, B(JitApi.IrOp.Add, Pc, U(1)));

    private JitApi.Value Pointer(int index)
    {
        int offset = SspConstants.PointerBase + (index & ~3);
        uint shift = (uint)((index & 3) * 8);
        return And(Shr(_b.LoadState(offset, JitApi.IrType.I32), shift), SspConstants.ByteMask);
    }

    private void Pointer(int index, JitApi.Value value)
    {
        int offset = SspConstants.PointerBase + (index & ~3);
        uint shift = (uint)((index & 3) * 8);
        JitApi.Value old = _b.LoadState(offset, JitApi.IrType.I32);
        _b.StoreState(offset, B(JitApi.IrOp.Or, And(old, ~(SspConstants.ByteMask << (int)shift)),
            Shl(And(value, SspConstants.ByteMask), shift)));
    }

    private JitApi.Value SignedHigh(int register)
        => B(JitApi.IrOp.ShiftArithmetic, General(register), U(SspConstants.HighShift));

    private JitApi.Value Product()
    {
        JitApi.Value value = Shl(B(JitApi.IrOp.Multiply, SignedHigh(1), SignedHigh(2)), 1);
        General(7, value);
        return value;
    }

    private JitApi.Value CallValue(SspConstants.Helper helper, params JitApi.Value[] values)
        => _b.Call((int)helper, JitApi.IrType.I32, values);
    private void Call(SspConstants.Helper helper, params JitApi.Value[] values)
        => _b.Call((int)helper, null, values);

    private JitApi.Value ReadRegister(int register)
    {
        if (register <= 4) return High(register);
        switch (register)
        {
            case 5: return CallValue(SspConstants.Helper.StackRead);
            case 6: return Pc;
            case 7: return Shr(Product(), SspConstants.HighShift);
            case 15:
            {
                JitApi.Value previous = Word(B(JitApi.IrOp.Subtract, Pc, U(1)));
                JitApi.Value opcode = CallValue(SspConstants.Helper.ProgramRead, previous);
                Call(SspConstants.Helper.AccumulatorLowRead, opcode);
                return Word(General(3));
            }
            default: return CallValue(SspConstants.Helper.ExternalRead, U((uint)register));
        }
    }

    private void WriteRegister(int register, JitApi.Value value)
    {
        switch (register)
        {
            case 1: case 2: case 3: case 4:
                High(register, value);
                break;
            case 5:
                Call(SspConstants.Helper.StackWrite, value);
                break;
            case 6:
                PcWrite(value);
                break;
            case 15:
                General(3, B(JitApi.IrOp.Or, And(General(3), ~SspConstants.WordMask), Word(value)));
                break;
            default:
                if (register >= 8) Call(SspConstants.Helper.ExternalWrite, U((uint)register), value);
                break;
        }
    }

    private void Flags(JitApi.Value value, bool clearCarryOverflow)
    {
        uint mask = clearCarryOverflow ? SspConstants.FlagL | SspConstants.FlagZ | SspConstants.FlagV | SspConstants.FlagN : SspConstants.FlagZ | SspConstants.FlagN;
        JitApi.Value nz = _b.Choose(Eq(value, U(0)), U(SspConstants.FlagZ), And(Shr(value, SspConstants.HighShift), SspConstants.FlagN));
        High(4, B(JitApi.IrOp.Or, And(Status, ~mask), nz));
    }

    private JitApi.Value Condition(int instruction)
        => (instruction & 0xF0) switch
        {
            0 => U(1),
            0x50 => Eq(And(B(JitApi.IrOp.Xor, Status, U(unchecked((uint)instruction << 5))), SspConstants.FlagZ), U(0)),
            0x70 => Eq(And(B(JitApi.IrOp.Xor, Status, U(unchecked((uint)instruction << 7))), SspConstants.FlagN), U(0)),
            _ => U(0)
        };

    private void Arithmetic(int operation, JitApi.Value operand)
    {
        JitApi.Value accumulator = General(3);
        JitApi.Value result = operation switch
        {
            0x10 or 0x30 => B(JitApi.IrOp.Subtract, accumulator, operand),
            0x40 => B(JitApi.IrOp.Add, accumulator, operand),
            0x50 => B(JitApi.IrOp.And, accumulator, operand),
            0x60 => B(JitApi.IrOp.Or, accumulator, operand),
            0x70 => B(JitApi.IrOp.Xor, accumulator, operand),
            _ => throw new InvalidOperationException(SspConstants.StateError)
        };
        if (operation != 0x30) General(3, result);
        Flags(result, operation is 0x10 or 0x30 or 0x40);
    }
}
