using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Samsung.SSP1601.Ssp1601DynarecConstants;

namespace RetroMediaLab.Chips.CPU.Samsung.SSP1601;

internal sealed partial class Ssp1601InstructionEmitter
{
    private readonly J.Builder _b;
    private readonly J.Key _key;

    internal Ssp1601InstructionEmitter(J.Key key)
    {
        _key = key;
        _b = new J.Builder(key, N.StateBytes, floatingStatusObservable: false);
    }

    private J.Value U(uint value) => _b.Constant(value);
    private J.Value B(J.IrOp operation, J.Value left, J.Value right)
        => _b.Binary(operation, left, right, J.IrType.I32);
    private J.Value And(J.Value value, uint mask) => B(J.IrOp.And, value, U(mask));
    private J.Value Shl(J.Value value, uint count) => B(J.IrOp.ShiftLeft, value, U(count));
    private J.Value Shr(J.Value value, uint count) => B(J.IrOp.ShiftRight, value, U(count));
    private J.Value Eq(J.Value left, J.Value right) => B(J.IrOp.Equal, left, right);
    private J.Value Word(J.Value value) => And(value, N.WordMask);
    private J.Value General(int register)
        => _b.LoadState(N.GeneralBase + register * N.RegisterBytes, J.IrType.I32);
    private void General(int register, J.Value value)
        => _b.StoreState(N.GeneralBase + register * N.RegisterBytes, value);
    private J.Value High(int register) => Shr(General(register), N.HighShift);
    private void High(int register, J.Value value)
        => General(register, B(J.IrOp.Or, And(General(register), N.WordMask), Shl(value, N.HighShift)));
    private J.Value Status => High(4);
    private J.Value Pc => _b.LoadState(N.RawPcOffset, J.IrType.I32);
    private void PcWrite(J.Value value) => _b.StoreState(N.RawPcOffset, Word(value));
    private void AdvancePc() => _b.StoreState(N.RawPcOffset, B(J.IrOp.Add, Pc, U(1)));

    private J.Value Pointer(int index)
    {
        int offset = N.PointerBase + (index & ~3);
        uint shift = (uint)((index & 3) * 8);
        return And(Shr(_b.LoadState(offset, J.IrType.I32), shift), N.ByteMask);
    }

    private void Pointer(int index, J.Value value)
    {
        int offset = N.PointerBase + (index & ~3);
        uint shift = (uint)((index & 3) * 8);
        J.Value old = _b.LoadState(offset, J.IrType.I32);
        _b.StoreState(offset, B(J.IrOp.Or, And(old, ~(N.ByteMask << (int)shift)),
            Shl(And(value, N.ByteMask), shift)));
    }

    private J.Value SignedHigh(int register)
        => B(J.IrOp.ShiftArithmetic, General(register), U(N.HighShift));

    private J.Value Product()
    {
        J.Value value = Shl(B(J.IrOp.Multiply, SignedHigh(1), SignedHigh(2)), 1);
        General(7, value);
        return value;
    }

    private J.Value CallValue(N.Helper helper, params J.Value[] values)
        => _b.Call((int)helper, J.IrType.I32, values);
    private void Call(N.Helper helper, params J.Value[] values)
        => _b.Call((int)helper, null, values);

    private J.Value ReadRegister(int register)
    {
        if (register <= 4) return High(register);
        switch (register)
        {
            case 5: return CallValue(N.Helper.StackRead);
            case 6: return Pc;
            case 7: return Shr(Product(), N.HighShift);
            case 15:
            {
                J.Value previous = Word(B(J.IrOp.Subtract, Pc, U(1)));
                J.Value opcode = CallValue(N.Helper.ProgramRead, previous);
                Call(N.Helper.AccumulatorLowRead, opcode);
                return Word(General(3));
            }
            default: return CallValue(N.Helper.ExternalRead, U((uint)register));
        }
    }

    private void WriteRegister(int register, J.Value value)
    {
        switch (register)
        {
            case 1: case 2: case 3: case 4:
                High(register, value);
                break;
            case 5:
                Call(N.Helper.StackWrite, value);
                break;
            case 6:
                PcWrite(value);
                break;
            case 15:
                General(3, B(J.IrOp.Or, And(General(3), ~N.WordMask), Word(value)));
                break;
            default:
                if (register >= 8) Call(N.Helper.ExternalWrite, U((uint)register), value);
                break;
        }
    }

    private void Flags(J.Value value, bool clearCarryOverflow)
    {
        uint mask = clearCarryOverflow ? N.FlagL | N.FlagZ | N.FlagV | N.FlagN : N.FlagZ | N.FlagN;
        J.Value nz = _b.Choose(Eq(value, U(0)), U(N.FlagZ), And(Shr(value, N.HighShift), N.FlagN));
        High(4, B(J.IrOp.Or, And(Status, ~mask), nz));
    }

    private J.Value Condition(int instruction)
        => (instruction & 0xF0) switch
        {
            0 => U(1),
            0x50 => Eq(And(B(J.IrOp.Xor, Status, U(unchecked((uint)instruction << 5))), N.FlagZ), U(0)),
            0x70 => Eq(And(B(J.IrOp.Xor, Status, U(unchecked((uint)instruction << 7))), N.FlagN), U(0)),
            _ => U(0)
        };

    private void Arithmetic(int operation, J.Value operand)
    {
        J.Value accumulator = General(3);
        J.Value result = operation switch
        {
            0x10 or 0x30 => B(J.IrOp.Subtract, accumulator, operand),
            0x40 => B(J.IrOp.Add, accumulator, operand),
            0x50 => B(J.IrOp.And, accumulator, operand),
            0x60 => B(J.IrOp.Or, accumulator, operand),
            0x70 => B(J.IrOp.Xor, accumulator, operand),
            _ => throw new InvalidOperationException(N.StateError)
        };
        if (operation != 0x30) General(3, result);
        Flags(result, operation is 0x10 or 0x30 or 0x40);
    }
}
