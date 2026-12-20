using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

internal static partial class Arm26Compilation
{
    internal static Dynarec.Value Constant(Dynarec.RegionBuilder builder, uint value)
        => builder.Constant(Dynarec.DataType.I32, value);
    internal static Dynarec.Value Constant(Dynarec.RegionBuilder builder, ulong value)
        => builder.Constant(Dynarec.DataType.I64, value);
    internal static Dynarec.Value EmitBinary(Dynarec.RegionBuilder builder, Dynarec.IrOp operation,
        Dynarec.Value left, Dynarec.Value right, Dynarec.DataType type)
        => builder.Emit(operation, type, left, right);
    internal static Dynarec.Value EmitUnary(Dynarec.RegionBuilder builder, Dynarec.IrOp operation,
        Dynarec.Value value, Dynarec.DataType type) => builder.Emit(operation, type, value);
    internal static Dynarec.Value Select(Dynarec.RegionBuilder builder, Dynarec.Value condition,
        Dynarec.Value taken, Dynarec.Value other)
        => builder.Emit(Dynarec.IrOp.Select, taken.Type, condition, taken, other);

    internal readonly record struct ArithmeticResult(
        Dynarec.Value Result, Dynarec.Value Carry, Dynarec.Value Overflow);
    internal readonly record struct DataResult(
        Dynarec.Value Result, Dynarec.Value Carry, Dynarec.Value Overflow, bool Arithmetic, bool Test);

    private static Dynarec.Value Binary(Dynarec.RegionBuilder builder, Dynarec.IrOp operation,
        Dynarec.Value left, Dynarec.Value right)
        => EmitBinary(builder, operation, left, right, Dynarec.DataType.I32);
    private static Dynarec.Value Not(Dynarec.RegionBuilder builder, Dynarec.Value value)
        => EmitUnary(builder, Dynarec.IrOp.Not, value, Dynarec.DataType.I32);
    private static Dynarec.Value NonZero(Dynarec.RegionBuilder builder, Dynarec.Value value)
        => Binary(builder, Dynarec.IrOp.Xor,
            Binary(builder, Dynarec.IrOp.Equal, value, Constant(builder, 0u)), Constant(builder, 1u));
    internal static Dynarec.Value CarryBit(Dynarec.RegionBuilder builder, Dynarec.Value status)
        => NonZero(builder, Binary(builder, Dynarec.IrOp.And, status, Constant(builder, Arm26Constants.Carry)));

    internal static ArithmeticResult AddWithCarry(Dynarec.RegionBuilder builder,
        Dynarec.Value left, Dynarec.Value right, Dynarec.Value carryIn, bool flags)
    {
        if (!flags)
        {
            Dynarec.Value sum = Binary(builder, Dynarec.IrOp.Add, left, right);
            return new(Binary(builder, Dynarec.IrOp.Add, sum, carryIn), Dynarec.Value.None, Dynarec.Value.None);
        }
        Dynarec.Value wideLeft = EmitUnary(builder, Dynarec.IrOp.ZeroExtend, left, Dynarec.DataType.I64);
        Dynarec.Value wideRight = EmitUnary(builder, Dynarec.IrOp.ZeroExtend, right, Dynarec.DataType.I64);
        Dynarec.Value wideCarry = EmitUnary(builder, Dynarec.IrOp.ZeroExtend, carryIn, Dynarec.DataType.I64);
        Dynarec.Value total = EmitBinary(builder, Dynarec.IrOp.Add, wideLeft, wideRight, Dynarec.DataType.I64);
        total = EmitBinary(builder, Dynarec.IrOp.Add, total, wideCarry, Dynarec.DataType.I64);
        Dynarec.Value result = EmitUnary(builder, Dynarec.IrOp.Truncate, total, Dynarec.DataType.I32);
        Dynarec.Value upper = EmitBinary(builder, Dynarec.IrOp.ShiftRight, total,
            Constant(builder, (uint)Arm26Constants.WordBits), Dynarec.DataType.I64);
        Dynarec.Value carry = EmitUnary(builder, Dynarec.IrOp.Truncate, upper, Dynarec.DataType.I32);
        Dynarec.Value changedSign = Binary(builder, Dynarec.IrOp.Xor, left, result);
        Dynarec.Value sameSign = Not(builder, Binary(builder, Dynarec.IrOp.Xor, left, right));
        Dynarec.Value overflow = NonZero(builder, Binary(builder, Dynarec.IrOp.And,
            Binary(builder, Dynarec.IrOp.And, sameSign, changedSign), Constant(builder, Arm26Constants.Negative)));
        return new(result, carry, overflow);
    }

    internal static DataResult Data(Dynarec.RegionBuilder builder, ArmDataOperation operation,
        Dynarec.Value left, Dynarec.Value right, Dynarec.Value carryIn, Dynarec.Value shifterCarry, bool flags)
    {
        bool test = operation is >= ArmDataOperation.Test and <= ArmDataOperation.CompareNegative;
        flags |= test;
        ArithmeticResult arithmetic;
        switch (operation)
        {
            case ArmDataOperation.Subtract:
            case ArmDataOperation.Compare:
                arithmetic = AddWithCarry(builder, left, Not(builder, right), Constant(builder, 1u), flags);
                break;
            case ArmDataOperation.ReverseSubtract:
                arithmetic = AddWithCarry(builder, right, Not(builder, left), Constant(builder, 1u), flags);
                break;
            case ArmDataOperation.Add:
            case ArmDataOperation.CompareNegative:
                arithmetic = AddWithCarry(builder, left, right, Constant(builder, 0u), flags);
                break;
            case ArmDataOperation.AddCarry:
                arithmetic = AddWithCarry(builder, left, right, carryIn, flags);
                break;
            case ArmDataOperation.SubtractCarry:
                arithmetic = AddWithCarry(builder, left, Not(builder, right), carryIn, flags);
                break;
            case ArmDataOperation.ReverseSubtractCarry:
                arithmetic = AddWithCarry(builder, right, Not(builder, left), carryIn, flags);
                break;
            default:
                Dynarec.Value value = operation switch
                {
                    ArmDataOperation.And or ArmDataOperation.Test
                        => Binary(builder, Dynarec.IrOp.And, left, right),
                    ArmDataOperation.ExclusiveOr or ArmDataOperation.TestEqual
                        => Binary(builder, Dynarec.IrOp.Xor, left, right),
                    ArmDataOperation.Or => Binary(builder, Dynarec.IrOp.Or, left, right),
                    ArmDataOperation.Move => right,
                    ArmDataOperation.BitClear => Binary(builder, Dynarec.IrOp.And, left, Not(builder, right)),
                    ArmDataOperation.MoveNot => Not(builder, right),
                    _ => throw new ArgumentOutOfRangeException(nameof(operation))
                };
                return new(value, shifterCarry, Dynarec.Value.None, false, test);
        }
        return new(arithmetic.Result, arithmetic.Carry, arithmetic.Overflow, true, test);
    }

    internal static Dynarec.Value Flags(Dynarec.RegionBuilder builder, Dynarec.Value previous, DataResult operation)
    {
        uint replaced = operation.Arithmetic ? Arm26Constants.FlagsMask : Arm26Constants.Negative | Arm26Constants.Zero | Arm26Constants.Carry;
        Dynarec.Value kept = Binary(builder, Dynarec.IrOp.And, previous, Constant(builder, ~replaced));
        Dynarec.Value negative = Binary(builder, Dynarec.IrOp.And, operation.Result, Constant(builder, Arm26Constants.Negative));
        Dynarec.Value zero = Select(builder, Binary(builder, Dynarec.IrOp.Equal,
            operation.Result, Constant(builder, 0u)), Constant(builder, Arm26Constants.Zero), Constant(builder, 0u));
        Dynarec.Value carry = Select(builder, operation.Carry, Constant(builder, Arm26Constants.Carry), Constant(builder, 0u));
        Dynarec.Value result = Binary(builder, Dynarec.IrOp.Or, kept, negative);
        result = Binary(builder, Dynarec.IrOp.Or, result, zero);
        result = Binary(builder, Dynarec.IrOp.Or, result, carry);
        if (operation.Arithmetic)
        {
            Dynarec.Value overflow = Select(builder, operation.Overflow,
                Constant(builder, Arm26Constants.Overflow), Constant(builder, 0u));
            result = Binary(builder, Dynarec.IrOp.Or, result, overflow);
        }
        return result;
    }
}
