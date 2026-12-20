using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Enums;
using Z80ArithmeticConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Constants.Z80ArithmeticConstants;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Compilation;

internal static partial class Z80CompilationArithmetic
{
    internal readonly record struct Result(Dynarec.Value Value, Dynarec.Value Flags);
    internal readonly record struct Rotation(Dynarec.Value Value, Dynarec.Value Carry);

    internal static Dynarec.Value Condition(Dynarec.RegionBuilder builder,
        Dynarec.Value flags, int condition)
    {
        uint mask = (condition / 2) switch
        {
            0 => Z80ArithmeticConstants.Zero,
            1 => Z80ArithmeticConstants.Carry,
            2 => Z80ArithmeticConstants.ParityOverflow,
            3 => Z80ArithmeticConstants.Sign,
            _ => throw new ArgumentOutOfRangeException(nameof(condition))
        };
        Dynarec.Value clear = builder.Emit(Dynarec.IrOp.Equal, Dynarec.DataType.I32,
            Mask(builder, flags, mask), Constant(builder, 0));
        return (condition & 1) == 0 ? clear : Xor(builder, clear, Constant(builder, 1));
    }

    private static Dynarec.Value Constant(Dynarec.RegionBuilder builder, uint value)
        => builder.Constant(Dynarec.DataType.I32, value);
    private static Dynarec.Value Binary(Dynarec.RegionBuilder builder, Dynarec.IrOp operation,
        Dynarec.Value left, Dynarec.Value right)
        => builder.Emit(operation, Dynarec.DataType.I32, left, right);
    private static Dynarec.Value Mask(Dynarec.RegionBuilder builder, Dynarec.Value value, uint mask)
        => Binary(builder, Dynarec.IrOp.And, value, Constant(builder, mask));
    private static Dynarec.Value Shift(Dynarec.RegionBuilder builder, Dynarec.Value value, int bits)
        => Binary(builder, Dynarec.IrOp.ShiftRight, value, Constant(builder, checked((uint)bits)));
    private static Dynarec.Value Or(Dynarec.RegionBuilder builder, Dynarec.Value left, Dynarec.Value right)
        => Binary(builder, Dynarec.IrOp.Or, left, right);
    private static Dynarec.Value Xor(Dynarec.RegionBuilder builder, Dynarec.Value left, Dynarec.Value right)
        => Binary(builder, Dynarec.IrOp.Xor, left, right);

    internal static Dynarec.Value Byte(Dynarec.RegionBuilder builder, Dynarec.Value value)
        => Mask(builder, value, Z80ArithmeticConstants.ByteMask);
    internal static Dynarec.Value Word(Dynarec.RegionBuilder builder, Dynarec.Value value)
        => Mask(builder, value, Z80ArithmeticConstants.WordMask);
    internal static Dynarec.Value Parity(Dynarec.RegionBuilder builder, Z80CompilationFlags.Access access,
        Dynarec.Value value)
        => Mask(builder, access.Read(builder, Z80FlagsTable.Parity, Byte(builder, value)), Z80ArithmeticConstants.ParityOverflow);

    internal static Result AddSubtract8(Dynarec.RegionBuilder builder, Z80CompilationFlags.Access access,
        Dynarec.Value left, Dynarec.Value right, Dynarec.Value carry, bool subtract, bool compare = false)
        => Arithmetic(builder, access, Byte(builder, left), Byte(builder, right), carry, subtract, true, compare);
    internal static Result IncrementDecrement8(Dynarec.RegionBuilder builder, Z80CompilationFlags.Access access,
        Dynarec.Value value, Dynarec.Value flags, bool decrement)
        => Increment(builder, access, Byte(builder, value), flags, decrement);
    internal static Result Logic8(Dynarec.RegionBuilder builder, Z80CompilationFlags.Access access,
        Dynarec.Value left, Dynarec.Value right, int operation)
        => Logic(builder, access, operation, Byte(builder, left), Byte(builder, right));
    internal static Result RotateOperand(Dynarec.RegionBuilder builder, Z80CompilationFlags.Access access,
        Dynarec.Value value, Dynarec.Value flags, int operation, bool accumulator)
        => Rotate(builder, access, operation, Byte(builder, value), flags, accumulator);
    internal static Dynarec.Value BitOperand(Dynarec.RegionBuilder builder, Dynarec.Value value,
        Dynarec.Value undocumented, Dynarec.Value flags, int bit)
        => Bit(builder, bit, value, flags, undocumented);
    internal static Result Add16Word(Dynarec.RegionBuilder builder, Dynarec.Value left,
        Dynarec.Value right, Dynarec.Value flags)
    {
        Result result = Add16(builder, Word(builder, left), Word(builder, right), flags);
        return new(Word(builder, result.Value), result.Flags);
    }
    internal static Result Carry16Word(Dynarec.RegionBuilder builder, Dynarec.Value left,
        Dynarec.Value right, Dynarec.Value flags, bool subtract)
    {
        Result result = Carry16(builder, Word(builder, left), Word(builder, right), flags, subtract);
        return new(Word(builder, result.Value), result.Flags);
    }

    internal static Dynarec.Value ComplementCarry(Dynarec.RegionBuilder builder, Dynarec.Value value,
        Dynarec.Value flags, Dynarec.Value history, bool complement, bool withHistory)
    {
        Dynarec.Value undocumented = withHistory
            ? Or(builder, value, Binary(builder, Dynarec.IrOp.And, flags,
                builder.Emit(Dynarec.IrOp.Not, Dynarec.DataType.I32, history))) : value;
        Dynarec.Value carry = complement
            ? Mask(builder, Xor(builder, flags, Constant(builder, Z80ArithmeticConstants.Carry)), Z80ArithmeticConstants.Carry)
            : Constant(builder, Z80ArithmeticConstants.Carry);
        Dynarec.Value half = complement
            ? builder.Emit(Dynarec.IrOp.Select, Dynarec.DataType.I32, Mask(builder, flags, Z80ArithmeticConstants.Carry),
                Constant(builder, Z80ArithmeticConstants.HalfCarry), Constant(builder, 0))
            : Constant(builder, 0);
        return Or(builder,
            Mask(builder, flags, Z80ArithmeticConstants.Sign | Z80ArithmeticConstants.Zero | Z80ArithmeticConstants.ParityOverflow),
            Or(builder, Mask(builder, undocumented, Z80ArithmeticConstants.ResultBits), Or(builder, carry, half)));
    }

    internal static Rotation Rotate8(Dynarec.RegionBuilder builder, int operation,
        Dynarec.Value value, Dynarec.Value flags)
    {
        Dynarec.Value carry = operation is 0 or 2 or 4 or 6
            ? Shift(builder, Mask(builder, value, Z80ArithmeticConstants.Sign), Z80ArithmeticConstants.ByteBits - 1)
            : Mask(builder, value, Z80ArithmeticConstants.Carry);
        Dynarec.Value ShiftLeft(Dynarec.Value operand, int bits)
            => Binary(builder, Dynarec.IrOp.ShiftLeft, operand, Constant(builder, checked((uint)bits)));
        Dynarec.Value oldCarry = Mask(builder, flags, Z80ArithmeticConstants.Carry);
        Dynarec.Value result = operation switch
        {
            0 => Or(builder, ShiftLeft(value, 1), carry),
            1 => Or(builder, Shift(builder, value, 1), ShiftLeft(carry, Z80ArithmeticConstants.ByteBits - 1)),
            2 => Or(builder, ShiftLeft(value, 1), oldCarry),
            3 => Or(builder, Shift(builder, value, 1), ShiftLeft(oldCarry, Z80ArithmeticConstants.ByteBits - 1)),
            4 => ShiftLeft(value, 1),
            5 => Or(builder, Shift(builder, value, 1), Mask(builder, value, Z80ArithmeticConstants.Sign)),
            6 => Or(builder, ShiftLeft(value, 1), Constant(builder, 1)),
            7 => Shift(builder, value, 1),
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };
        return new(Mask(builder, result, Z80ArithmeticConstants.ByteMask), carry);
    }

    internal static Dynarec.Value Bit(Dynarec.RegionBuilder builder, int bit,
        Dynarec.Value value, Dynarec.Value flags, Dynarec.Value undocumented)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)bit, (uint)Z80ArithmeticConstants.ByteBits);
        Dynarec.Value tested = Mask(builder, value, 1u << bit);
        Dynarec.Value condition = Binary(builder, Dynarec.IrOp.Equal, tested, Constant(builder, 0));
        Dynarec.Value resultFlags = builder.Emit(Dynarec.IrOp.Select, Dynarec.DataType.I32, condition,
            Constant(builder, Z80ArithmeticConstants.Zero | Z80ArithmeticConstants.ParityOverflow),
            Mask(builder, tested, Z80ArithmeticConstants.Sign));
        return Or(builder,
            Or(builder, Mask(builder, flags, Z80ArithmeticConstants.Carry), Constant(builder, Z80ArithmeticConstants.HalfCarry)),
            Or(builder, resultFlags, Mask(builder, undocumented, Z80ArithmeticConstants.ResultBits)));
    }

    // The full result retains bit 16. Each execution model stores its own register width.
    internal static Result Add16(Dynarec.RegionBuilder builder, Dynarec.Value left,
        Dynarec.Value right, Dynarec.Value flags)
    {
        Dynarec.Value result = Binary(builder, Dynarec.IrOp.Add, left, right);
        Dynarec.Value half = Mask(builder, Shift(builder,
            Xor(builder, Xor(builder, left, result), right), Z80ArithmeticConstants.ByteBits),
            Z80ArithmeticConstants.HalfCarry);
        Dynarec.Value carry = Mask(builder, Shift(builder, result, Z80ArithmeticConstants.WordBits),
            Z80ArithmeticConstants.Carry);
        Dynarec.Value undocumented = Mask(builder, Shift(builder, result, Z80ArithmeticConstants.ByteBits),
            Z80ArithmeticConstants.ResultBits);
        Dynarec.Value retained = Mask(builder, flags,
            Z80ArithmeticConstants.Sign | Z80ArithmeticConstants.Zero | Z80ArithmeticConstants.ParityOverflow);
        return new(result, Or(builder, retained, Or(builder, half, Or(builder, carry, undocumented))));
    }

    internal static Result Carry16(Dynarec.RegionBuilder builder, Dynarec.Value left,
        Dynarec.Value right, Dynarec.Value flags, bool subtract)
    {
        Dynarec.Value carryIn = Mask(builder, flags, Z80ArithmeticConstants.Carry);
        Dynarec.Value result = Binary(builder, subtract ? Dynarec.IrOp.Subtract : Dynarec.IrOp.Add,
            Binary(builder, subtract ? Dynarec.IrOp.Subtract : Dynarec.IrOp.Add, left, right), carryIn);
        Dynarec.Value half = Mask(builder, Shift(builder,
            Xor(builder, Xor(builder, left, result), right), Z80ArithmeticConstants.ByteBits),
            Z80ArithmeticConstants.HalfCarry);
        Dynarec.Value carry = Mask(builder, Shift(builder, result, Z80ArithmeticConstants.WordBits),
            Z80ArithmeticConstants.Carry);
        Dynarec.Value highFlags = Mask(builder, Shift(builder, result, Z80ArithmeticConstants.ByteBits),
            Z80ArithmeticConstants.Sign | Z80ArithmeticConstants.ResultBits);
        Dynarec.Value zero = builder.Emit(Dynarec.IrOp.Select, Dynarec.DataType.I32,
            Binary(builder, Dynarec.IrOp.Equal, Mask(builder, result, Z80ArithmeticConstants.WordMask), Constant(builder, 0)),
            Constant(builder, Z80ArithmeticConstants.Zero), Constant(builder, 0));
        Dynarec.Value overflow = Binary(builder, Dynarec.IrOp.And,
            subtract ? Xor(builder, right, left)
                : Xor(builder, Xor(builder, right, left), Constant(builder, Z80ArithmeticConstants.WordSign)),
            Xor(builder, subtract ? left : right, result));
        overflow = Shift(builder, Mask(builder, overflow, Z80ArithmeticConstants.WordSign),
            Z80ArithmeticConstants.WordOverflowShift);
        Dynarec.Value computed = Or(builder, Or(builder, half, carry),
            Or(builder, Or(builder, highFlags, zero), overflow));
        if (subtract) computed = Or(builder, computed, Constant(builder, Z80ArithmeticConstants.Subtract));
        return new(result, computed);
    }
}
