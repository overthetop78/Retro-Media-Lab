using RetroMediaLab.Chips.Common.Dynarec;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

internal static partial class Arm26Ir
{
    internal readonly record struct ArithmeticResult(
        Jit.Value Result, Jit.Value Carry, Jit.Value Overflow);
    internal readonly record struct DataResult(
        Jit.Value Result, Jit.Value Carry, Jit.Value Overflow, bool Arithmetic, bool Test);

    private static Jit.Value Binary(Jit.Builder builder, Jit.IrOp operation,
        Jit.Value left, Jit.Value right)
        => builder.Binary(operation, left, right, Jit.IrType.I32);
    private static Jit.Value Not(Jit.Builder builder, Jit.Value value)
        => builder.Unary(Jit.IrOp.Not, value, Jit.IrType.I32);
    private static Jit.Value NonZero(Jit.Builder builder, Jit.Value value)
        => Binary(builder, Jit.IrOp.Xor,
            Binary(builder, Jit.IrOp.Equal, value, builder.Constant(0u)), builder.Constant(1u));
    internal static Jit.Value CarryBit(Jit.Builder builder, Jit.Value status)
        => NonZero(builder, Binary(builder, Jit.IrOp.And, status, builder.Constant(C.Carry)));

    internal static ArithmeticResult AddWithCarry(Jit.Builder builder,
        Jit.Value left, Jit.Value right, Jit.Value carryIn, bool flags)
    {
        if (!flags)
        {
            Jit.Value sum = Binary(builder, Jit.IrOp.Add, left, right);
            return new(Binary(builder, Jit.IrOp.Add, sum, carryIn), Jit.Value.None, Jit.Value.None);
        }
        Jit.Value wideLeft = builder.Unary(Jit.IrOp.ZeroExtend, left, Jit.IrType.I64);
        Jit.Value wideRight = builder.Unary(Jit.IrOp.ZeroExtend, right, Jit.IrType.I64);
        Jit.Value wideCarry = builder.Unary(Jit.IrOp.ZeroExtend, carryIn, Jit.IrType.I64);
        Jit.Value total = builder.Binary(Jit.IrOp.Add, wideLeft, wideRight, Jit.IrType.I64);
        total = builder.Binary(Jit.IrOp.Add, total, wideCarry, Jit.IrType.I64);
        Jit.Value result = builder.Unary(Jit.IrOp.Truncate, total, Jit.IrType.I32);
        Jit.Value upper = builder.Binary(Jit.IrOp.ShiftRight, total,
            builder.Constant((uint)C.WordBits), Jit.IrType.I64);
        Jit.Value carry = builder.Unary(Jit.IrOp.Truncate, upper, Jit.IrType.I32);
        Jit.Value changedSign = Binary(builder, Jit.IrOp.Xor, left, result);
        Jit.Value sameSign = Not(builder, Binary(builder, Jit.IrOp.Xor, left, right));
        Jit.Value overflow = NonZero(builder, Binary(builder, Jit.IrOp.And,
            Binary(builder, Jit.IrOp.And, sameSign, changedSign), builder.Constant(C.Negative)));
        return new(result, carry, overflow);
    }

    internal static DataResult Data(Jit.Builder builder, ArmDataOperation operation,
        Jit.Value left, Jit.Value right, Jit.Value carryIn, Jit.Value shifterCarry, bool flags)
    {
        bool test = operation is >= ArmDataOperation.Test and <= ArmDataOperation.CompareNegative;
        flags |= test;
        ArithmeticResult arithmetic;
        switch (operation)
        {
            case ArmDataOperation.Subtract:
            case ArmDataOperation.Compare:
                arithmetic = AddWithCarry(builder, left, Not(builder, right), builder.Constant(1u), flags);
                break;
            case ArmDataOperation.ReverseSubtract:
                arithmetic = AddWithCarry(builder, right, Not(builder, left), builder.Constant(1u), flags);
                break;
            case ArmDataOperation.Add:
            case ArmDataOperation.CompareNegative:
                arithmetic = AddWithCarry(builder, left, right, builder.Constant(0u), flags);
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
                Jit.Value value = operation switch
                {
                    ArmDataOperation.And or ArmDataOperation.Test
                        => Binary(builder, Jit.IrOp.And, left, right),
                    ArmDataOperation.ExclusiveOr or ArmDataOperation.TestEqual
                        => Binary(builder, Jit.IrOp.Xor, left, right),
                    ArmDataOperation.Or => Binary(builder, Jit.IrOp.Or, left, right),
                    ArmDataOperation.Move => right,
                    ArmDataOperation.BitClear => Binary(builder, Jit.IrOp.And, left, Not(builder, right)),
                    ArmDataOperation.MoveNot => Not(builder, right),
                    _ => throw new ArgumentOutOfRangeException(nameof(operation))
                };
                return new(value, shifterCarry, Jit.Value.None, false, test);
        }
        return new(arithmetic.Result, arithmetic.Carry, arithmetic.Overflow, true, test);
    }

    internal static Jit.Value Flags(Jit.Builder builder, Jit.Value previous, DataResult operation)
    {
        uint replaced = operation.Arithmetic ? C.FlagsMask : C.Negative | C.Zero | C.Carry;
        Jit.Value kept = Binary(builder, Jit.IrOp.And, previous, builder.Constant(~replaced));
        Jit.Value negative = Binary(builder, Jit.IrOp.And, operation.Result, builder.Constant(C.Negative));
        Jit.Value zero = builder.Choose(Binary(builder, Jit.IrOp.Equal,
            operation.Result, builder.Constant(0u)), builder.Constant(C.Zero), builder.Constant(0u));
        Jit.Value carry = builder.Choose(operation.Carry, builder.Constant(C.Carry), builder.Constant(0u));
        Jit.Value result = Binary(builder, Jit.IrOp.Or, kept, negative);
        result = Binary(builder, Jit.IrOp.Or, result, zero);
        result = Binary(builder, Jit.IrOp.Or, result, carry);
        if (operation.Arithmetic)
        {
            Jit.Value overflow = builder.Choose(operation.Overflow,
                builder.Constant(C.Overflow), builder.Constant(0u));
            result = Binary(builder, Jit.IrOp.Or, result, overflow);
        }
        return result;
    }
}
