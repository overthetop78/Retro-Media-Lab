using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Constants;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Enums;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Compilation;

internal static partial class Z80CompilationArithmetic
{

    private static Dynarec.Value Choose(Dynarec.RegionBuilder builder, Z80CompilationFlags.Access access,
        Dynarec.Value condition, Dynarec.Value taken, Dynarec.Value other)
        => builder.Emit(Dynarec.IrOp.Select, taken.Type, condition, taken, other);
    private static Dynarec.Value Bin(Dynarec.RegionBuilder b, Z80CompilationFlags.Access access, Dynarec.IrOp op, Dynarec.Value a, Dynarec.Value c)
        => b.Emit(op, Dynarec.DataType.I32, a, c);
    private static Dynarec.Value And(Dynarec.RegionBuilder b, Z80CompilationFlags.Access access, Dynarec.Value value, uint mask)
        => Bin(b, access, Dynarec.IrOp.And, value, b.Constant(Dynarec.DataType.I32, mask));
    private static Dynarec.Value Or(Dynarec.RegionBuilder b, Z80CompilationFlags.Access access, Dynarec.Value a, Dynarec.Value c) => Bin(b, access, Dynarec.IrOp.Or, a, c);
    private static Dynarec.Value Xor(Dynarec.RegionBuilder b, Z80CompilationFlags.Access access, Dynarec.Value a, Dynarec.Value c) => Bin(b, access, Dynarec.IrOp.Xor, a, c);
    private static Dynarec.Value Byte(Dynarec.RegionBuilder b, Z80CompilationFlags.Access access, Dynarec.Value value) => And(b, access, value, Z80ArithmeticConstants.ByteMask);
    private static Dynarec.Value Shl(Dynarec.RegionBuilder b, Z80CompilationFlags.Access access, Dynarec.Value value, int bits)
        => Bin(b, access, Dynarec.IrOp.ShiftLeft, value, b.Constant(Dynarec.DataType.I32, checked((uint)bits)));
    private static Dynarec.Value Shr(Dynarec.RegionBuilder b, Z80CompilationFlags.Access access, Dynarec.Value value, int bits)
        => Bin(b, access, Dynarec.IrOp.ShiftRight, value, b.Constant(Dynarec.DataType.I32, checked((uint)bits)));
    private static Dynarec.Value NonZero(Dynarec.RegionBuilder b, Z80CompilationFlags.Access access, Dynarec.Value value)
        => Bin(b, access, Dynarec.IrOp.LessUnsigned, b.Constant(Dynarec.DataType.I32, 0u), value);
    private static Dynarec.Value Equal(Dynarec.RegionBuilder b, Z80CompilationFlags.Access access, Dynarec.Value a, Dynarec.Value c) => Bin(b, access, Dynarec.IrOp.Equal, a, c);
    private static Dynarec.Value Read(Dynarec.RegionBuilder b, Z80CompilationFlags.Access access, Z80FlagsTable table, Dynarec.Value index)
        => access.Read(b, table, index);

    internal static Result Increment(Dynarec.RegionBuilder b, Z80CompilationFlags.Access access, Dynarec.Value value, Dynarec.Value flags, bool decrement)
    {
        Dynarec.Value result = Byte(b, access, Bin(b, access, decrement ? Dynarec.IrOp.Subtract : Dynarec.IrOp.Add, value, b.Constant(Dynarec.DataType.I32, 1u)));
        Dynarec.Value computed = Read(b, access, decrement ? Z80FlagsTable.Decrement : Z80FlagsTable.Increment, result);
        return new(result, Or(b, access, And(b, access, flags, Z80ArithmeticConstants.Carry), computed));
    }

    internal static Result Arithmetic(Dynarec.RegionBuilder b, Z80CompilationFlags.Access access, Dynarec.Value accumulator, Dynarec.Value operand,
        Dynarec.Value flags, bool subtract, bool withCarry, bool compare = false)
    {
        Dynarec.Value carry = withCarry ? And(b, access, flags, Z80ArithmeticConstants.Carry) : b.Constant(Dynarec.DataType.I32, 0u);
        Dynarec.Value result = subtract
            ? Bin(b, access, Dynarec.IrOp.Subtract, Bin(b, access, Dynarec.IrOp.Subtract, accumulator, operand), carry)
            : Bin(b, access, Dynarec.IrOp.Add, Bin(b, access, Dynarec.IrOp.Add, accumulator, operand), carry);
        result = Byte(b, access, result);
        Dynarec.Value index = Or(b, access, Shl(b, access, carry, Z80ArithmeticConstants.WordBits), Or(b, access, Shl(b, access, accumulator, Z80ArithmeticConstants.ByteBits), result));
        Dynarec.Value computed = Read(b, access, subtract ? Z80FlagsTable.Subtract : Z80FlagsTable.Add, index);
        if (compare)
            computed = Or(b, access, And(b, access, computed, unchecked((uint)~(Z80ArithmeticConstants.ResultBits))), And(b, access, operand, Z80ArithmeticConstants.ResultBits));
        return new(result, computed);
    }

    internal static Result Logic(Dynarec.RegionBuilder b, Z80CompilationFlags.Access access, int operation, Dynarec.Value accumulator, Dynarec.Value operand)
    {
        Dynarec.Value result = Byte(b, access, Bin(b, access, operation switch
        {
            4 => Dynarec.IrOp.And,
            5 => Dynarec.IrOp.Xor,
            6 => Dynarec.IrOp.Or,
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        }, accumulator, operand));
        Dynarec.Value flags = Read(b, access, Z80FlagsTable.Parity, result);
        if (operation == 4) flags = Or(b, access, flags, b.Constant(Dynarec.DataType.I32, (uint)Z80ArithmeticConstants.HalfCarry));
        return new(result, flags);
    }

    internal static Result Rotate(Dynarec.RegionBuilder b, Z80CompilationFlags.Access access, int operation, Dynarec.Value value, Dynarec.Value flags,
        bool accumulator = false)
    {
        var rotation = Z80CompilationArithmetic.Rotate8(b, operation, value, flags);
        Dynarec.Value result = rotation.Value;
        Dynarec.Value carry = rotation.Carry;
        Dynarec.Value computed = accumulator
            ? Or(b, access, And(b, access, flags, Z80ArithmeticConstants.Sign | Z80ArithmeticConstants.Zero | Z80ArithmeticConstants.ParityOverflow), And(b, access, result, Z80ArithmeticConstants.ResultBits))
            : Read(b, access, Z80FlagsTable.Parity, result);
        return new(result, Or(b, access, computed, carry));
    }

    internal static Result DecimalAdjust(Dynarec.RegionBuilder b, Z80CompilationFlags.Access access, Dynarec.Value accumulator, Dynarec.Value flags)
    {
        Dynarec.Value subtract = NonZero(b, access, And(b, access, flags, Z80ArithmeticConstants.Subtract));
        Dynarec.Value low = Or(b, access, NonZero(b, access, And(b, access, flags, Z80ArithmeticConstants.HalfCarry)),
            Bin(b, access, Dynarec.IrOp.LessUnsigned, b.Constant(Dynarec.DataType.I32, (uint)Z80ArithmeticConstants.DecimalDigitMaximum), And(b, access, accumulator, Z80ArithmeticConstants.NibbleMask)));
        Dynarec.Value excessive = Bin(b, access, Dynarec.IrOp.LessUnsigned, b.Constant(Dynarec.DataType.I32, (uint)Z80ArithmeticConstants.DecimalMaximum), accumulator);
        Dynarec.Value high = Or(b, access, NonZero(b, access, And(b, access, flags, Z80ArithmeticConstants.Carry)), excessive);
        Dynarec.Value lowAmount = Choose(b, access, subtract,
            b.Constant(Dynarec.DataType.I32, unchecked((uint)-Z80ArithmeticConstants.DecimalLowCorrection)), b.Constant(Dynarec.DataType.I32, (uint)Z80ArithmeticConstants.DecimalLowCorrection));
        Dynarec.Value highAmount = Choose(b, access, subtract,
            b.Constant(Dynarec.DataType.I32, unchecked((uint)-Z80ArithmeticConstants.DecimalHighCorrection)), b.Constant(Dynarec.DataType.I32, (uint)Z80ArithmeticConstants.DecimalHighCorrection));
        Dynarec.Value value = Byte(b, access, Bin(b, access, Dynarec.IrOp.Add, accumulator, Choose(b, access, low, lowAmount, b.Constant(Dynarec.DataType.I32, 0u))));
        value = Byte(b, access, Bin(b, access, Dynarec.IrOp.Add, value, Choose(b, access, high, highAmount, b.Constant(Dynarec.DataType.I32, 0u))));
        Dynarec.Value computed = Or(b, access, Or(b, access, And(b, access, flags, Z80ArithmeticConstants.Carry | Z80ArithmeticConstants.Subtract), excessive),
            Or(b, access, And(b, access, Xor(b, access, accumulator, value), Z80ArithmeticConstants.HalfCarry), Read(b, access, Z80FlagsTable.Parity, value)));
        return new(value, computed);
    }

}
