using System.Diagnostics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal partial class Sh4Interpreter
{
    private static int GetN(uint opcode)
    {
        return (int)((opcode >> 8) & 0xF);
    }
    private static int GetM(uint opcode)
    {
        return (int)((opcode >> 4) & 0xF);
    }

    private static double GetDoubleN(Sh4Context context, uint opcode)
    {
        return context.GetDouble((int)((opcode >> 9) & 7));
    }
    private static double GetDoubleM(Sh4Context context, uint opcode)
    {
        return context.GetDouble((int)((opcode >> 5) & 7));
    }
    private static void SetDoubleN(Sh4Context context, uint opcode, double value)
    {
        context.SetDouble((int)((opcode >> 9) & 7), value);
    }

    // SH-4 NaN payloads must not pass through a host floating-point return register.
    private static ulong ReadDoubleBits(Sh4Context context, int register)
    {
        int high = register & ~1;
        return ((ulong)context.FloatingBits(high) << 32) | context.FloatingBits(high + 1);
    }

    private static void WriteDoubleBits(Sh4Context context, int register, ulong bits)
    {
        int high = register & ~1;
        context.FloatingBits(high) = (uint)(bits >> 32);
        context.FloatingBits(high + 1) = (uint)bits;
    }

    internal partial void Execute_i1111_nnnn_mmmm_0000(Sh4Context context, uint opcode) =>
        ExecuteAddOrMultiply(context, opcode);

    internal partial void Execute_i1111_nnnn_mmmm_0001(Sh4Context context, uint opcode) =>
        ExecuteAddOrMultiply(context, opcode);

    internal partial void Execute_i1111_nnnn_mmmm_0010(Sh4Context context, uint opcode) =>
        ExecuteAddOrMultiply(context, opcode);

    private static void ExecuteAddOrMultiply(Sh4Context context, uint opcode)
    {
        bool wide = context.Fpscr.Pr;
        int fractionBits = wide ? 52 : 23;
        int bias = wide ? 1023 : 127;
        ulong left = wide ? ReadDoubleBits(context, GetN(opcode)) : context.FloatingBits(GetN(opcode));
        ulong right = wide ? ReadDoubleBits(context, GetM(opcode)) : context.FloatingBits(GetM(opcode));
        if (wide && TryFastDoubleArithmetic(context, opcode, left, right, out ulong fastDouble))
        {
            WriteDoubleBits(context, GetN(opcode), fastDouble);
            return;
        }
        if (!wide && TryFastSingleArithmetic(context, opcode, (uint)left, (uint)right, out uint fastResult))
        {
            context.FloatingBits(GetN(opcode)) = fastResult;
            return;
        }
        ulong result = (opcode & 15) == 2
            ? MultiplyFloatingBits(context, left, right, fractionBits, bias)
            : AddFloatingBits(context, left, right, fractionBits, bias, subtract: (opcode & 1) != 0);
        if (wide)
            WriteDoubleBits(context, GetN(opcode), result);
        else
            context.FloatingBits(GetN(opcode)) = (uint)result;
    }

    private static bool TryFastSingleArithmetic(Sh4Context context, uint opcode, uint leftBits, uint rightBits, out uint result)
    {
        result = 0;
        if (context.Fpscr.RoundingMode != 0 || context.Fpscr.EnableOverflow
            || context.Fpscr.EnableUnderflow || context.Fpscr.EnableInexact)
            return false;
        uint leftMagnitude = leftBits & 0x7FFFFFFF;
        uint rightMagnitude = rightBits & 0x7FFFFFFF;
        if (leftMagnitude >= 0x7F800000 || rightMagnitude >= 0x7F800000
            || (leftMagnitude != 0 && leftMagnitude < 0x00800000)
            || (rightMagnitude != 0 && rightMagnitude < 0x00800000))
            return false;
        int operation = (int)(opcode & 15);
        if (operation == 3 && rightMagnitude == 0)
            return false;
        float left = BitConverter.UInt32BitsToSingle(leftBits);
        float right = BitConverter.UInt32BitsToSingle(rightBits);
        float value = operation switch
        {
            0 => left + right,
            1 => left - right,
            2 => left * right,
            3 => left / right,
            _ => throw new UnreachableException()
        };
        uint bits = BitConverter.SingleToUInt32Bits(value);
        uint magnitude = bits & 0x7FFFFFFF;
        bool exactZero = operation < 2
            ? (operation == 0 ? (double)left + right : (double)left - right) == 0
            : leftMagnitude == 0 || rightMagnitude == 0;
        if (magnitude >= 0x7F800000 || (magnitude < 0x00800000
            && !(magnitude == 0 && exactZero)))
            return false;
        bool inexact;
        if (operation == 2)
        {
            // A binary32 product has at most 48 significant bits: binary64 is exact.
            inexact = (double)left * right != value;
        }
        else if (operation == 3)
        {
            inexact = (double)value * right != left;
        }
        else
        {
            int distance = Math.Abs((int)(leftMagnitude >> 23) - (int)(rightMagnitude >> 23));
            // Up to 29 exponent positions, the exact sum fits in binary64's 53 bits.
            // Beyond that, a nonzero smaller operand necessarily makes binary32 inexact.
            inexact = leftMagnitude != 0 && rightMagnitude != 0 && (distance > 29
                || (operation == 0 ? (double)left + right : (double)left - right) != value);
        }
        PublishFpuCauses(context, inexact ? Sh4FpuCause.Inexact : Sh4FpuCause.None);
        result = bits;
        return true;
    }

    private static bool TryFastDoubleArithmetic(Sh4Context context, uint opcode, ulong leftBits, ulong rightBits, out ulong result)
    {
        result = 0;
        if (context.Fpscr.RoundingMode != 0 || context.Fpscr.Dn || context.Fpscr.EnableOverflow
            || context.Fpscr.EnableUnderflow || context.Fpscr.EnableInexact)
            return false;
        const ulong sign = 0x8000000000000000;
        const ulong minimum = 0x0010000000000000;
        const ulong infinity = 0x7FF0000000000000;
        ulong a = leftBits & ~sign;
        ulong b = rightBits & ~sign;
        if (a >= infinity || b >= infinity || (a != 0 && a < minimum) || (b != 0 && b < minimum))
            return false;
        int operation = (int)(opcode & 15);
        if (operation == 3 && b == 0)
            return false;
        double left = BitConverter.UInt64BitsToDouble(leftBits);
        double right = BitConverter.UInt64BitsToDouble(rightBits);
        double value = operation switch
        {
            0 => left + right,
            1 => left - right,
            2 => left * right,
            3 => left / right,
            _ => throw new UnreachableException()
        };
        ulong bits = BitConverter.DoubleToUInt64Bits(value);
        ulong magnitude = bits & ~sign;
        if (magnitude >= infinity || (magnitude < minimum
            && !(magnitude == 0 && (operation < 2 || a == 0 || b == 0))))
            return false;
        bool inexact = false;
        if (operation < 2)
        {
            // Error-free TwoSum under nearest rounding and gradual underflow.
            double effectiveRight = operation == 0 ? right : -right;
            double virtualRight = value - left;
            double error = (left - (value - virtualRight)) + (effectiveRight - virtualRight);
            inexact = error != 0;
        }
        else if (a != 0 && b != 0)
        {
            ulong leftSignificand = minimum | (a & (minimum - 1));
            ulong rightSignificand = minimum | (b & (minimum - 1));
            ulong resultSignificand = minimum | (magnitude & (minimum - 1));
            int leftExponent = (int)(a >> 52);
            int rightExponent = (int)(b >> 52);
            int resultExponent = (int)(magnitude >> 52);
            int shift = operation == 2 ? resultExponent - leftExponent - rightExponent + 1075
                : leftExponent - rightExponent - resultExponent + 1075;
            // The shifted 53-bit significand must remain representable in UInt128.
            if ((uint)shift > 75)
                return false;
            inexact = operation == 2
                ? (UInt128)leftSignificand * rightSignificand != (UInt128)resultSignificand << shift
                : (UInt128)resultSignificand * rightSignificand != (UInt128)leftSignificand << shift;
        }
        PublishFpuCauses(context, inexact ? Sh4FpuCause.Inexact : Sh4FpuCause.None);
        result = bits;
        return true;
    }

    private static ulong AddFloatingBits(Sh4Context context, ulong left, ulong right, int fractionBits, int bias, bool subtract)
    {
        ulong hidden = 1ul << fractionBits;
        ulong infinity = (ulong)(2 * bias + 1) << fractionBits;
        ulong signBit = infinity + hidden;
        if (subtract)
            right ^= signBit;
        ulong a = left & (signBit - 1);
        ulong b = right & (signBit - 1);
        bool oppositeSigns = ((left ^ right) & signBit) != 0;
        if (a > infinity || b > infinity || (oppositeSigns && a == infinity && b == infinity))
        {
            ulong signalingBit = hidden >> 1;
            bool invalid = (a == infinity && b == infinity) || (a > infinity && (a & signalingBit) != 0)
                || (b > infinity && (b & signalingBit) != 0);
            return PublishFpuResult(context, infinity | (signalingBit - 1), invalid ? Sh4FpuCause.Invalid : Sh4FpuCause.None);
        }
        if (context.Fpscr.Dn)
        {
            if (a < hidden) a = 0;
            if (b < hidden) b = 0;
        }
        else if ((a != 0 && a < hidden) || (b != 0 && b < hidden))
            PublishFpuCauses(context, Sh4FpuCause.Error);

        ulong sign = (a >= b ? left : right) & signBit;
        if (a < b)
            (a, b) = (b, a);
        if (a == infinity || b == 0)
        {
            PublishFpuCauses(context, Sh4FpuCause.None);
            return a == 0 && oppositeSigns ? 0 : sign | a;
        }

        int exponent = (int)(a >> fractionBits) - bias;
        int distance = exponent + bias - (int)(b >> fractionBits);
        // Keep guard, round and sticky bits while aligning the smaller operand.
        ulong larger = (hidden | (a & (hidden - 1))) << 3;
        ulong smaller = ShiftRightWithSticky((hidden | (b & (hidden - 1))) << 3, distance);
        ulong sum = oppositeSigns ? larger - smaller : larger + smaller;
        if (sum == 0)
            return FinishRoundedArithmetic(context, 0, fractionBits, bias, exponent, 0, false);
        if (sum >= hidden << 4)
        {
            sum = ShiftRightWithSticky(sum, 1);
            exponent++;
        }
        else if (sum < hidden << 3)
        {
            int shift = Math.Min(fractionBits + 3 - System.Numerics.BitOperations.Log2(sum), exponent + bias - 1);
            sum <<= shift;
            exponent -= shift;
        }
        ulong significand = sum >> 3;
        ulong remainder = sum & 7;
        if (context.Fpscr.RoundingMode == 0 && (remainder > 4 || (remainder == 4 && (significand & 1) != 0)))
            significand++;
        return FinishRoundedArithmetic(context, sign, fractionBits, bias, exponent, significand, remainder != 0);
    }

    private static ulong ShiftRightWithSticky(ulong value, int shift)
    {
        if (shift == 0) return value;
        if (shift >= 64) return value == 0 ? 0ul : 1ul;
        return (value >> shift) | ((value << (64 - shift)) != 0 ? 1ul : 0ul);
    }

    private static ulong MultiplyFloatingBits(Sh4Context context, ulong left, ulong right, int fractionBits, int bias)
    {
        ulong hidden = 1ul << fractionBits;
        ulong infinity = (ulong)(2 * bias + 1) << fractionBits;
        ulong signBit = infinity + hidden;
        ulong sign = (left ^ right) & signBit;
        ulong a = left & (signBit - 1);
        ulong b = right & (signBit - 1);
        if (context.Fpscr.Dn)
        {
            if (a < hidden) a = 0;
            if (b < hidden) b = 0;
        }
        ulong signalingBit = hidden >> 1;
        if (a > infinity || b > infinity || (a == infinity && b == 0) || (b == infinity && a == 0))
        {
            bool invalid = (a <= infinity && b <= infinity) || (a > infinity && (a & signalingBit) != 0)
                || (b > infinity && (b & signalingBit) != 0);
            return PublishFpuResult(context, infinity | (signalingBit - 1), invalid ? Sh4FpuCause.Invalid : Sh4FpuCause.None);
        }
        if ((a != 0 && a < hidden) || (b != 0 && b < hidden))
            PublishFpuCauses(context, Sh4FpuCause.Error);
        if (a == 0 || b == 0 || a == infinity || b == infinity)
        {
            PublishFpuCauses(context, Sh4FpuCause.None);
            return sign | (a == infinity || b == infinity ? infinity : 0);
        }

        if (fractionBits == 23)
        {
            ulong product32 = (hidden | (a & (hidden - 1))) * (hidden | (b & (hidden - 1)));
            int extra32 = (int)(product32 >> 47);
            int exponent32 = (int)(a >> 23) + (int)(b >> 23) - 254 + extra32;
            int shift32 = 23 + extra32 + Math.Max(0, -126 - exponent32);
            ulong significand32 = 0;
            bool inexact32 = true;
            if (shift32 < 64)
            {
                significand32 = product32 >> shift32;
                ulong half32 = 1ul << (shift32 - 1);
                ulong remainder32 = product32 & ((half32 - 1) | half32);
                inexact32 = remainder32 != 0;
                if (context.Fpscr.RoundingMode == 0
                    && (remainder32 > half32 || (remainder32 == half32 && (significand32 & 1) != 0)))
                    significand32++;
            }
            return FinishRoundedArithmetic(context, sign, 23, 127, exponent32, significand32, inexact32);
        }
        UInt128 product = (UInt128)(hidden | (a & (hidden - 1))) * (hidden | (b & (hidden - 1)));
        int extra = (int)(product >> (2 * fractionBits + 1));
        int exponent = (int)(a >> fractionBits) + (int)(b >> fractionBits) - 2 * bias + extra;
        int shift = fractionBits + extra + Math.Max(0, 1 - bias - exponent);
        ulong significand = 0;
        bool inexact = true;
        if (shift < 128)
        {
            significand = (ulong)(product >> shift);
            UInt128 half = UInt128.One << (shift - 1);
            UInt128 remainder = product & ((half - 1) | half);
            inexact = remainder != 0;
            if (context.Fpscr.RoundingMode == 0 && (remainder > half || (remainder == half && (significand & 1) != 0)))
                significand++;
        }
        return FinishRoundedArithmetic(context, sign, fractionBits, bias, exponent, significand, inexact);
    }

    internal partial void Execute_i1111_nnnn_mmmm_0011(Sh4Context context, uint opcode)
    {
        bool wide = context.Fpscr.Pr;
        int n = GetN(opcode);
        int m = GetM(opcode);
        ulong numerator = wide ? ReadDoubleBits(context, n) : context.FloatingBits(n);
        ulong divisor = wide ? ReadDoubleBits(context, m) : context.FloatingBits(m);
        if (wide && TryFastDoubleArithmetic(context, opcode, numerator, divisor, out ulong fastDouble))
        {
            WriteDoubleBits(context, n, fastDouble);
            return;
        }
        if (!wide && TryFastSingleArithmetic(context, opcode, (uint)numerator, (uint)divisor, out uint fastResult))
        {
            context.FloatingBits(n) = fastResult;
            return;
        }
        int fractionBits = wide ? 52 : 23;
        if (!TrySpecialDivision(context, numerator, divisor, fractionBits,
            wide ? 0x7ff0000000000000ul : 0x7f800000u, out ulong quotient))
            quotient = DivideNormal(context, numerator, divisor, fractionBits, wide ? 1023 : 127);
        if (wide)
            WriteDoubleBits(context, n, quotient);
        else
            context.FloatingBits(n) = (uint)quotient;
    }

    private static ulong DivideNormal(Sh4Context context, ulong left, ulong right, int fractionBits, int bias)
    {
        ulong hidden = 1ul << fractionBits;
        ulong fractionMask = hidden - 1;
        int exponentMask = 2 * bias + 1;
        ulong sign = (left ^ right) & ((ulong)(exponentMask + 1) << fractionBits);
        int exponent = ((int)(left >> fractionBits) & exponentMask) - ((int)(right >> fractionBits) & exponentMask);
        ulong numerator = hidden | (left & fractionMask);
        ulong divisor = hidden | (right & fractionMask);
        if (numerator < divisor)
        {
            numerator <<= 1;
            exponent--;
        }

        int shift = fractionBits + Math.Min(0, exponent + bias - 1);
        bool nearest = context.Fpscr.RoundingMode == 0;
        ulong significand;
        bool inexact;
        if (shift < 0)
        {
            // Below one subnormal unit. An exact tie rounds to the even zero.
            significand = nearest && shift == -1 && numerator > divisor ? 1ul : 0;
            inexact = true;
        }
        else
        {
            ulong remainder;
            if (fractionBits == 23)
                (significand, remainder) = ulong.DivRem(numerator << shift, divisor);
            else
            {
                var (q, r) = UInt128.DivRem((UInt128)numerator << shift, divisor);
                significand = (ulong)q;
                remainder = (ulong)r;
            }
            ulong twiceRemainder = remainder * 2;
            inexact = remainder != 0;
            if (nearest && (twiceRemainder > divisor || (twiceRemainder == divisor && (significand & 1) != 0)))
                significand++;
        }
        return FinishRoundedArithmetic(context, sign, fractionBits, bias, exponent, significand, inexact);
    }

    private static ulong FinishRoundedArithmetic(Sh4Context context, ulong sign, int fractionBits, int bias,
        int exponent, ulong significand, bool inexact)
    {
        ulong hidden = 1ul << fractionBits;
        ulong fractionMask = hidden - 1;
        int exponentMask = 2 * bias + 1;
        bool nearest = context.Fpscr.RoundingMode == 0;
        if (significand == hidden * 2)
        {
            exponent++;
            significand = hidden;
        }

        Sh4FpuCause causes = inexact ? Sh4FpuCause.Inexact : Sh4FpuCause.None;
        ulong magnitude;
        if (exponent > bias)
        {
            causes = Sh4FpuCause.Overflow | Sh4FpuCause.Inexact;
            magnitude = ((ulong)exponentMask << fractionBits) - (nearest ? 0ul : 1ul);
        }
        else if (significand < hidden)
        {
            if (context.Fpscr.Dn && (significand != 0 || inexact))
            {
                significand = 0;
                causes |= Sh4FpuCause.Inexact;
            }
            if ((causes & Sh4FpuCause.Inexact) != 0)
                causes |= Sh4FpuCause.Underflow;
            magnitude = significand;
        }
        else
            magnitude = ((ulong)Math.Max(1, exponent + bias) << fractionBits) | (significand & fractionMask);

        return PublishFpuResult(context, sign | magnitude, causes,
            context.Fpscr.EnableOverflow || context.Fpscr.EnableUnderflow || context.Fpscr.EnableInexact);
    }

    private static bool TrySpecialDivision(Sh4Context context, ulong left, ulong right,
        int fractionBits, ulong infinity, out ulong result)
    {
        ulong minimumNormal = 1ul << fractionBits;
        ulong signBit = infinity + minimumNormal;
        ulong n = left & (signBit - 1);
        ulong d = right & (signBit - 1);
        result = (left ^ right) & signBit;
        if (n >= minimumNormal && n < infinity && d >= minimumNormal && d < infinity)
            return false;

        if (context.Fpscr.Dn)
        {
            if (n < minimumNormal) n = 0;
            if (d < minimumNormal) d = 0;
        }

        Sh4FpuCause cause = Sh4FpuCause.None;
        if (n > infinity || d > infinity || (n == d && (d == 0 || d == infinity)))
        {
            ulong signalingBit = minimumNormal >> 1;
            if ((n <= infinity && d <= infinity) || (n > infinity && (n & signalingBit) != 0)
                || (d > infinity && (d & signalingBit) != 0))
                cause = Sh4FpuCause.Invalid;
            result = infinity | (signalingBit - 1);
        }
        else if (d == 0)
        {
            if (n != infinity) cause = Sh4FpuCause.DivideByZero;
            result |= infinity;
        }
        else if (d < minimumNormal || (n != 0 && n < minimumNormal))
            cause = Sh4FpuCause.Error;
        else if (n == infinity)
            result |= infinity;

        result = PublishFpuResult(context, result, cause);
        return true;
    }

    private static ulong PublishFpuResult(Sh4Context context, ulong result, Sh4FpuCause causes, bool arithmeticTrap = false)
    {
        PublishFpuCauses(context, causes, arithmeticTrap);
        return result;
    }

    private static void PublishFpuCauses(Sh4Context context, Sh4FpuCause causes, bool arithmeticTrap = false)
    {
        if (context.Fpscr.PublishCauses(causes) || arithmeticTrap)
            throw new Sh4InstructionException(unchecked(context.ProgramCounter - 2), Sh4ExceptionEvent.FpuError);
    }

    private static void CompareFloatingPoint(Sh4Context context, uint opcode, bool greaterThan)
    {
        bool doublePrecision = context.Fpscr.Pr;
        int fractionBits = doublePrecision ? 52 : 23;
        ulong sign = 1UL << (doublePrecision ? 63 : 31);
        ulong infinity = doublePrecision ? 0x7ff0000000000000UL : 0x7f800000UL;
        ulong signalingBit = 1UL << (fractionBits - 1);
        ulong left = doublePrecision ? ReadDoubleBits(context, GetN(opcode))
            : context.FloatingBits(GetN(opcode));
        ulong right = doublePrecision ? ReadDoubleBits(context, GetM(opcode))
            : context.FloatingBits(GetM(opcode));
        ulong leftMagnitude = left & ~sign;
        ulong rightMagnitude = right & ~sign;
        bool leftNaN = leftMagnitude > infinity;
        bool rightNaN = rightMagnitude > infinity;
        bool invalid = (leftNaN && ((left & signalingBit) != 0 || greaterThan))
            || (rightNaN && ((right & signalingBit) != 0 || greaterThan));
        PublishFpuCauses(context, invalid ? Sh4FpuCause.Invalid : Sh4FpuCause.None);
        if (leftNaN || rightNaN)
        {
            context.StatusRegister.T = false;
            return;
        }

        if (context.Fpscr.Dn)
        {
            ulong minimumNormal = 1UL << fractionBits;
            if (leftMagnitude < minimumNormal) leftMagnitude = 0;
            if (rightMagnitude < minimumNormal) rightMagnitude = 0;
        }

        bool leftNegative = (left & sign) != 0 && leftMagnitude != 0;
        bool rightNegative = (right & sign) != 0 && rightMagnitude != 0;
        context.StatusRegister.T = greaterThan
            ? leftNegative != rightNegative ? !leftNegative
                : leftNegative ? leftMagnitude < rightMagnitude : leftMagnitude > rightMagnitude
            : leftNegative == rightNegative && leftMagnitude == rightMagnitude;
    }

    internal partial void Execute_i1111_nnnn_mmmm_0100(Sh4Context context, uint opcode) =>
        CompareFloatingPoint(context, opcode, greaterThan: false);

    internal partial void Execute_i1111_nnnn_mmmm_0101(Sh4Context context, uint opcode) =>
        CompareFloatingPoint(context, opcode, greaterThan: true);

    internal partial void Execute_i1111_nnnn_mmmm_0110(Sh4Context context, uint opcode)
    {
        if (!context.Fpscr.Sz)
        {
            int n = GetN(opcode);
            int m = GetM(opcode);

            context.FloatingBits(n) = context.ReadMemory32(context.GeneralRegister(m) + context.GeneralRegister(0));
        }
        else
        {
            int n = GetN(opcode)>>1;
            int m = GetM(opcode);
            if (((opcode >> 8) & 1) == 0)
                context.DoubleBits(n) = context.ReadMemory64(context.GeneralRegister(m) + context.GeneralRegister(0));
            else
                context.ExtendedDoubleBits(n) = context.ReadMemory64(context.GeneralRegister(m) + context.GeneralRegister(0));
        }
    }

    internal partial void Execute_i1111_nnnn_mmmm_0111(Sh4Context context, uint opcode)
    {
        if (!context.Fpscr.Sz)
        {
            int n = GetN(opcode);
            int m = GetM(opcode);

            context.WriteMemory32(context.GeneralRegister(0) + context.GeneralRegister(n), context.FloatingBits(m));
        }
        else
        {
            int n = GetN(opcode);
            int m = GetM(opcode)>>1;
            if (((opcode >> 4) & 0x1) == 0)
                context.WriteMemory64(context.GeneralRegister(n) + context.GeneralRegister(0), context.DoubleBits(m));
            else
                context.WriteMemory64(context.GeneralRegister(n) + context.GeneralRegister(0), context.ExtendedDoubleBits(m));
        }
    }

    internal partial void Execute_i1111_nnnn_mmmm_1000(Sh4Context context, uint opcode)
    {
        if (!context.Fpscr.Sz)
        {
            int n = GetN(opcode);
            int m = GetM(opcode);
            context.FloatingBits(n) = context.ReadMemory32(context.GeneralRegister(m));
        }
        else
        {
            int n = GetN(opcode)>>1;
            int m = GetM(opcode);
            if (((opcode >> 8) & 1) == 0)
                context.DoubleBits(n) = context.ReadMemory64(context.GeneralRegister(m));
            else
                context.ExtendedDoubleBits(n) = context.ReadMemory64(context.GeneralRegister(m));
        }
    }

    internal partial void Execute_i1111_nnnn_mmmm_1001(Sh4Context context, uint opcode)
    {
        if (!context.Fpscr.Sz)
        {
            int n = GetN(opcode);
            int m = GetM(opcode);

            context.FloatingBits(n) = context.ReadMemory32(context.GeneralRegister(m));
            context.GeneralRegister(m) += 4;
        }
        else
        {
            int n = GetN(opcode)>>1;
            int m = GetM(opcode);
            if (((opcode >> 8) & 1) == 0)
                context.DoubleBits(n) = context.ReadMemory64(context.GeneralRegister(m));
            else
                context.ExtendedDoubleBits(n) = context.ReadMemory64(context.GeneralRegister(m));
            context.GeneralRegister(m) += 8;
        }
    }

    internal partial void Execute_i1111_nnnn_mmmm_1010(Sh4Context context, uint opcode)
    {
        if (!context.Fpscr.Sz)
        {
            int n = GetN(opcode);
            int m = GetM(opcode);
            context.WriteMemory32(context.GeneralRegister(n), context.FloatingBits(m));
        }
        else
        {
            int n = GetN(opcode);
            int m = GetM(opcode)>>1;

            if (((opcode >> 4) & 0x1) == 0)
                context.WriteMemory64(context.GeneralRegister(n), context.DoubleBits(m));
            else
                context.WriteMemory64(context.GeneralRegister(n), context.ExtendedDoubleBits(m));
        }
    }

    internal partial void Execute_i1111_nnnn_mmmm_1011(Sh4Context context, uint opcode)
    {
        if (!context.Fpscr.Sz)
        {
            int n = GetN(opcode);
            int m = GetM(opcode);

            uint address = context.GeneralRegister(n) - 4;

            context.WriteMemory32(address, context.FloatingBits(m));

            context.GeneralRegister(n) = address;
        }
        else
        {
            int n = GetN(opcode);
            int m = GetM(opcode)>>1;

            uint address = context.GeneralRegister(n) - 8;
            if (((opcode >> 4) & 0x1) == 0)
                context.WriteMemory64(address, context.DoubleBits(m));
            else
                context.WriteMemory64(address, context.ExtendedDoubleBits(m));

            context.GeneralRegister(n) = address;
        }
    }

    internal partial void Execute_i1111_nnnn_mmmm_1100(Sh4Context context, uint opcode)
    {
        if (!context.Fpscr.Sz)
        {
            int n = GetN(opcode);
            int m = GetM(opcode);
            context.FloatingRegister(n) = context.FloatingRegister(m);
        }
        else
        {
            int n = GetN(opcode)>>1;
            int m = GetM(opcode)>>1;
            switch ((opcode >> 4) & 0x11)
            {
                case 0x00:

                    context.DoubleBits(n) = context.DoubleBits(m);
                    break;

                case 0x01:

                    context.DoubleBits(n) = context.ExtendedDoubleBits(m);
                    break;

                case 0x10:

                    context.ExtendedDoubleBits(n) = context.DoubleBits(m);
                    break;

                case 0x11:

                    context.ExtendedDoubleBits(n) = context.ExtendedDoubleBits(m);
                    break;
            }
        }
    }

    internal partial void Execute_i1111_nnnn_0101_1101(Sh4Context context, uint opcode)
    {
        int n = GetN(opcode);

        if (!context.Fpscr.Pr)
            context.FloatingBits(n) &= 0x7FFFFFFF;
        else
            context.FloatingBits(n & 0xE) &= 0x7FFFFFFF;

    }

    internal partial void Execute_i1111_nnn0_1111_1101(Sh4Context context, uint opcode)
    {
        int n = GetN(opcode) & 0xE;

        if (!context.Fpscr.Pr)
        {
            uint phase = context.Fpul & 0xFFFF;

#if NATIVE_FSCA
                float rads = phase / (65536.0f / 2) * MathF.PI;

                context.FloatingRegisters[n + 0] = MathF.Sin(rads);
                context.FloatingRegisters[n + 1] = MathF.Cos(rads);

                context.FloatingRegister(n) = Sh4FloatingPoint.FixNaN(context.FloatingRegister(n));
                context.FloatingRegisters[n + 1] = Sh4FloatingPoint.FixNaN(context.FloatingRegisters[n + 1]);
#else
                (context.FloatingRegister(n), context.FloatingRegisters[n + 1]) = Sh4FscaTable.GetPair((int)phase);
#endif

        }
        else
            Unimplemented("FSCA : Double precision mode");
    }

    internal partial void Execute_i1111_nnnn_0111_1101(Sh4Context context, uint opcode)
    {
        if (context.Fpscr.Pr)
            Execute_iNotImplemented(context, opcode);
        int n = GetN(opcode);
        uint bits = context.FloatingBits(n);
        uint magnitude = bits & 0x7fffffffu;
        uint result;
        Sh4FpuCause cause;
        if (magnitude > 0x7f800000u)
        {
            result = 0x7fbfffffu;
            cause = (bits & 0x00400000u) != 0 ? Sh4FpuCause.Invalid : Sh4FpuCause.None;
        }
        else if (magnitude == 0 || (context.Fpscr.Dn && magnitude < 0x00800000u))
        {
            result = (bits & 0x80000000u) | 0x7f800000u;
            cause = Sh4FpuCause.DivideByZero;
        }
        else if ((bits & 0x80000000u) != 0)
        {
            result = 0x7fbfffffu;
            cause = Sh4FpuCause.Invalid;
        }
        else if (magnitude < 0x00800000u)
        {
            result = bits;
            cause = Sh4FpuCause.Error;
        }
        else if (magnitude == 0x7f800000u)
        {
            result = 0;
            cause = Sh4FpuCause.None;
        }
        else
        {
            result = BitConverter.SingleToUInt32Bits(1f / MathF.Sqrt(BitConverter.UInt32BitsToSingle(bits)));
            cause = Sh4FpuCause.Inexact;
        }
        context.FloatingBits(n) = (uint)PublishFpuResult(context, result, cause);
    }

    internal partial void Execute_i1111_nnnn_1011_1101(Sh4Context context, uint opcode)
    {

        if (!context.Fpscr.Pr)
            Execute_iNotImplemented(context, opcode);
        ulong bits = ReadDoubleBits(context, GetN(opcode));
        uint sign = (uint)(bits >> 32) & 0x80000000u;
        int exponent = (int)(bits >> 52) & 0x7ff;
        ulong fraction = bits & 0x000ffffffffffffful;
        if (exponent == 0x7ff)
        {
            PublishFpuCauses(context, (fraction & (1ul << 51)) != 0 ? Sh4FpuCause.Invalid : Sh4FpuCause.None);
            context.Fpul = fraction != 0 ? 0x7fbfffffu : sign | 0x7f800000u;
            return;
        }
        if (exponent == 0)
        {
            if (fraction != 0 && !context.Fpscr.Dn)
                PublishFpuCauses(context, Sh4FpuCause.Error);
            context.Fpul = (uint)FinishRoundedArithmetic(context, sign, 23, 127, 0, 0, false);
            return;
        }

        exponent -= 1023;
        ulong mantissa = (1ul << 52) | fraction;
        int shift = 29 + Math.Max(0, -126 - exponent);
        ulong retained = shift >= 64 ? 0 : mantissa >> shift;
        ulong lost = shift >= 64 ? mantissa : mantissa - (retained << shift);
        if (context.Fpscr.RoundingMode == 0 && shift <= 53)
        {
            ulong half = 1ul << (shift - 1);
            if (lost > half || (lost == half && (retained & 1) != 0))
                retained++;
        }
        context.Fpul = (uint)FinishRoundedArithmetic(context, sign, 23, 127, exponent, retained, lost != 0);
    }

    internal partial void Execute_i1111_nnnn_1010_1101(Sh4Context context, uint opcode)
    {
        if (!context.Fpscr.Pr)
            Execute_iNotImplemented(context, opcode);
        uint bits = context.Fpul;
        uint magnitude = bits & 0x7fffffffu;
        ulong sign = (ulong)(bits & 0x80000000u) << 32;
        ulong result;
        Sh4FpuCause cause = Sh4FpuCause.None;
        if (magnitude > 0x7f800000u)
        {
            cause = (bits & 0x00400000u) != 0 ? Sh4FpuCause.Invalid : Sh4FpuCause.None;
            result = 0x7ff7fffffffffffful;
        }
        else if (magnitude < 0x00800000u)
        {
            if (magnitude != 0 && !context.Fpscr.Dn)
                cause = Sh4FpuCause.Error;
            result = sign;
        }
        else
            result = BitConverter.DoubleToUInt64Bits(BitConverter.UInt32BitsToSingle(bits));

        WriteDoubleBits(context, GetN(opcode), PublishFpuResult(context, result, cause));
    }

    internal partial void Execute_i1111_nnmm_1110_1101(Sh4Context context, uint opcode)
    {
        int n = GetN(opcode) & 0xC;
        int m = (GetN(opcode) & 0x3) << 2;
        if (context.Fpscr.Pr)
            Execute_iNotImplemented(context, opcode);
        uint result = CalculateInnerProduct(context, context.FloatingRegisters.Slice(n, 4),
            context.FloatingRegisters.Slice(m, 4), 1, out Sh4FpuCause causes);
        PublishFpuCauses(context, causes,
            context.Fpscr.EnableOverflow || context.Fpscr.EnableUnderflow || context.Fpscr.EnableInexact);
        context.FloatingBits(n + 3) = result;
    }

    internal static uint CalculateInnerProduct(Sh4Context context, ReadOnlySpan<float> left,
        ReadOnlySpan<float> right, int stride, out Sh4FpuCause causes)
    {
        Span<double> products = stackalloc double[4];
        bool invalid = false, nan = false, positiveInfinity = false, negativeInfinity = false;
        for (int i = 0; i < 4; i++)
        {
            uint a = BitConverter.SingleToUInt32Bits(left[i]);
            uint b = BitConverter.SingleToUInt32Bits(right[i * stride]);
            uint x = a & 0x7fffffffu, y = b & 0x7fffffffu;
            if (context.Fpscr.Dn)
            {
                if (x < 0x00800000) { a &= 0x80000000; x = 0; }
                if (y < 0x00800000) { b &= 0x80000000; y = 0; }
            }
            invalid |= (x > 0x7f800000 && (x & 0x00400000) != 0)
                || (y > 0x7f800000 && (y & 0x00400000) != 0)
                || (x == 0 && y == 0x7f800000) || (y == 0 && x == 0x7f800000);
            nan |= x > 0x7f800000 || y > 0x7f800000;
            products[i] = 0;
            if (x > 0x7f800000 || y > 0x7f800000)
                continue;
            if (x == 0x7f800000 || y == 0x7f800000)
            {
                if (((a ^ b) & 0x80000000) == 0) positiveInfinity = true;
                else negativeInfinity = true;
            }
            else
                products[i] = (double)BitConverter.UInt32BitsToSingle(a) * BitConverter.UInt32BitsToSingle(b);
        }
        causes = Sh4FpuCause.None;
        if (invalid)
        {
            causes = Sh4FpuCause.Invalid;
            return 0x7fbfffff;
        }
        if (nan)
            return 0x7fbfffff;
        if (positiveInfinity && negativeInfinity)
        {
            causes = Sh4FpuCause.Invalid;
            return 0x7fbfffff;
        }
        if (positiveInfinity || negativeInfinity)
            return negativeInfinity ? 0xff800000u : 0x7f800000u;

        // Preserve the port's established finite calculation and addition order.
        // Renesas specifies I for this approximate vector operation even when the
        // numerical result happens to be exactly representable.
        double sum = products[0] + products[1];
        sum += products[2];
        sum += products[3];
        return FinishInnerProduct(context, sum, out causes);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static uint FinishInnerProduct(Sh4Context context, double sum, out Sh4FpuCause causes)
    {
        uint bits = BitConverter.SingleToUInt32Bits((float)sum);
        uint magnitude = bits & 0x7fffffffu;
        causes = Sh4FpuCause.Inexact;
        if (magnitude == 0x7f800000 || Math.Abs(sum) >= 3.4028236692093846E38)
        {
            causes |= Sh4FpuCause.Overflow;
            if (context.Fpscr.RoundingMode == 1)
                bits = (bits & 0x80000000u) | 0x7f7fffff;
        }
        else if (magnitude < 0x00800000)
        {
            causes |= Sh4FpuCause.Underflow;
            if (context.Fpscr.Dn)
                bits &= 0x80000000u;
        }
        return bits;
    }

    internal partial void Execute_i1111_nnnn_1000_1101(Sh4Context context, uint opcode)
    {
        if (context.Fpscr.Pr)
            return;

        int n = GetN(opcode);

        context.FloatingRegister(n) = 0.0f;

    }

    internal partial void Execute_i1111_nnnn_1001_1101(Sh4Context context, uint opcode)
    {
        if (context.Fpscr.Pr)
            return;

        int n = GetN(opcode);

        context.FloatingRegister(n) = 1.0f;
    }

    internal partial void Execute_i1111_nnnn_0001_1101(Sh4Context context, uint opcode)
    {
        int n = GetN(opcode);

        context.Fpul = context.FloatingBits(n);
    }

    internal partial void Execute_i1111_nnnn_0000_1101(Sh4Context context, uint opcode)
    {
        int n = GetN(opcode);
        context.FloatingBits(n) = context.Fpul;
    }

    internal partial void Execute_i1111_nnnn_0010_1101(Sh4Context context, uint opcode)
    {
        int value = unchecked((int)context.Fpul);
        if (context.Fpscr.Pr)
        {
            PublishIntegerConversion(context, false);
            SetDoubleN(context, opcode, value);
            return;
        }

        uint magnitude = (uint)Math.Abs((long)value);
        int shift = Math.Max(0, System.Numerics.BitOperations.Log2(magnitude) - 23);
        uint retained = magnitude >> shift;
        uint discarded = magnitude - (retained << shift);
        if (discarded != 0 && context.Fpscr.RoundingMode == 0)
        {
            uint half = 1u << (shift - 1);
            if (discarded > half || (discarded == half && (retained & 1) != 0))
                retained++;
        }
        PublishIntegerConversion(context, discarded != 0);
        // The rounded integer (including +2^31) is exactly representable in binary32.
        long rounded = (long)retained << shift;
        context.FloatingRegister(GetN(opcode)) = value < 0 ? -rounded : rounded;
    }

    private static void PublishIntegerConversion(Sh4Context context, bool inexact)
    {
        PublishFpuCauses(context, inexact ? Sh4FpuCause.Inexact : Sh4FpuCause.None, context.Fpscr.EnableInexact);
    }

    internal partial void Execute_i1111_nnnn_0100_1101(Sh4Context context, uint opcode)
    {
        int n = GetN(opcode);
        context.FloatingBits(n) ^= 0x80000000;
    }

    internal partial void Execute_i1111_1011_1111_1101(Sh4Context context, uint opcode)
    {
         context.Fpscr.Fr = !context.Fpscr.Fr;

        context.UpdateFpscr();
    }

    internal partial void Execute_i1111_0011_1111_1101(Sh4Context context, uint opcode)
    {
        context.Fpscr.Sz = !context.Fpscr.Sz;
    }

    internal partial void Execute_i1111_nnnn_0110_1101(Sh4Context context, uint opcode)
    {
        bool wide = context.Fpscr.Pr;
        int fractionBits = wide ? 52 : 23;
        int bias = wide ? 1023 : 127;
        ulong hidden = 1ul << fractionBits;
        ulong infinity = (ulong)(2 * bias + 1) << fractionBits;
        ulong bits = wide ? ReadDoubleBits(context, GetN(opcode)) : context.FloatingBits(GetN(opcode));
        ulong sign = bits & (infinity + hidden);
        ulong magnitude = bits ^ sign;
        ulong result = bits;
        Sh4FpuCause cause = Sh4FpuCause.None;
        bool normal = magnitude >= hidden && magnitude < infinity && sign == 0;
        if (normal)
        {
            result = wide ? BitConverter.DoubleToUInt64Bits(Math.Sqrt(BitConverter.UInt64BitsToDouble(bits)))
                : BitConverter.SingleToUInt32Bits(MathF.Sqrt(BitConverter.UInt32BitsToSingle((uint)bits)));
            ulong root = hidden | (result & (hidden - 1));
            int shift = fractionBits + (int)(bits >> fractionBits) + bias - 2 * (int)(result >> fractionBits);
            UInt128 square = (UInt128)root * root;
            UInt128 input = (UInt128)(hidden | (bits & (hidden - 1))) << shift;
            if (square != input)
            {
                cause = Sh4FpuCause.Inexact;
                if (context.Fpscr.RoundingMode == 1 && square > input)
                    result--;
            }
        }
        else if (magnitude < hidden && (magnitude == 0 || context.Fpscr.Dn))
            result = sign;
        else if (magnitude > infinity || sign != 0)
        {
            if (magnitude <= infinity || (magnitude & (hidden >> 1)) != 0)
                cause = Sh4FpuCause.Invalid;
            result = infinity | ((hidden >> 1) - 1);
        }
        else if (magnitude < hidden)
            cause = Sh4FpuCause.Error;

        result = PublishFpuResult(context, result, cause, normal && context.Fpscr.EnableInexact);
        if (wide)
            WriteDoubleBits(context, GetN(opcode), result);
        else
            context.FloatingBits(GetN(opcode)) = (uint)result;
    }

    internal partial void Execute_i1111_nnnn_0011_1101(Sh4Context context, uint opcode)
    {
        double value = context.Fpscr.Pr ? GetDoubleN(context, opcode) : context.FloatingRegister(GetN(opcode));
        // Renesas specifies the interval after truncation. -2147483648.5 still fits.
        if (value > -2147483649.0 && value < 2147483648.0)
        {
            PublishFpuCauses(context, Sh4FpuCause.None);
            context.Fpul = unchecked((uint)(int)value);
        }
        else
        {
            PublishFpuCauses(context, Sh4FpuCause.Invalid);
            context.Fpul = value >= 2147483648.0 ? 0x7fffffffu : 0x80000000u;
        }
    }

    internal partial void Execute_i1111_nnnn_mmmm_1110(Sh4Context context, uint opcode)
    {
        if (context.Fpscr.Pr)
            Execute_iNotImplemented(context, opcode);
        int n = GetN(opcode);
        context.FloatingBits(n) = FusedMultiplyAddBits(context, context.FloatingBits(0),
            context.FloatingBits(GetM(opcode)), context.FloatingBits(n));
    }

    private static uint FusedMultiplyAddBits(Sh4Context context, uint left, uint right, uint addend)
    {
        const uint hidden = 0x00800000, infinity = 0x7f800000, signBit = 0x80000000;
        uint a = left & ~signBit, b = right & ~signBit, c = addend & ~signBit;
        uint productSign = (left ^ right) & signBit;
        bool signaling = (a > infinity && (a & 0x00400000) != 0)
            || (b > infinity && (b & 0x00400000) != 0) || (c > infinity && (c & 0x00400000) != 0);
        if (signaling)
            return (uint)PublishFpuResult(context, 0x7fbfffff, Sh4FpuCause.Invalid);
        if (a > infinity || b > infinity)
            return (uint)PublishFpuResult(context, 0x7fbfffff, Sh4FpuCause.None);
        if (context.Fpscr.Dn)
        {
            if (a < hidden) a = 0;
            if (b < hidden) b = 0;
            if (c < hidden) c = 0;
        }
        if ((a == 0 && b == infinity) || (b == 0 && a == infinity))
            return (uint)PublishFpuResult(context, 0x7fbfffff, Sh4FpuCause.Invalid);
        if ((a != 0 && a < hidden) || (b != 0 && b < hidden) || (c != 0 && c < hidden))
            PublishFpuCauses(context, Sh4FpuCause.Error);
        if (c > infinity)
            return (uint)PublishFpuResult(context, 0x7fbfffff, Sh4FpuCause.None);
        if (a == infinity || b == infinity)
        {
            if (c == infinity && productSign != (addend & signBit))
                return (uint)PublishFpuResult(context, 0x7fbfffff, Sh4FpuCause.Invalid);
            return (uint)PublishFpuResult(context, productSign | infinity, Sh4FpuCause.None);
        }
        if (c == infinity)
            return (uint)PublishFpuResult(context, addend, Sh4FpuCause.None);
        if (a == 0 || b == 0)
        {
            uint result = c == 0 ? productSign & addend : (addend & signBit) | c;
            return (uint)PublishFpuResult(context, result, Sh4FpuCause.None);
        }

        // A binary32 product has at most 48 significant bits. Keep its full
        // precision, plus guard/round/sticky, until the single final rounding.
        ulong product = (ulong)(hidden | (a & (hidden - 1))) * (hidden | (b & (hidden - 1)));
        int productTop = System.Numerics.BitOperations.Log2(product);
        int exponent = (int)(a >> 23) + (int)(b >> 23) - 254 + productTop - 46;
        ulong larger = product << (50 - productTop);
        ulong smaller = c == 0 ? 0 : (ulong)(hidden | (c & (hidden - 1))) << 27;
        int smallExponent = c == 0 ? exponent : (int)(c >> 23) - 127;
        uint sign = productSign;
        if (smallExponent > exponent || (smallExponent == exponent && smaller > larger))
        {
            (larger, smaller) = (smaller, larger);
            (exponent, smallExponent) = (smallExponent, exponent);
            sign = addend & signBit;
        }
        smaller = ShiftRightWithSticky(smaller, exponent - smallExponent);
        ulong sum = productSign == (addend & signBit) ? larger + smaller : larger - smaller;
        if (sum == 0)
            return (uint)FinishRoundedArithmetic(context, 0, 23, 127, exponent, 0, false);
        int top = System.Numerics.BitOperations.Log2(sum);
        exponent += top - 50;
        ulong rounded = top > 26 ? ShiftRightWithSticky(sum, top - 26) : sum << (26 - top);
        if (exponent < -126)
            rounded = ShiftRightWithSticky(rounded, -126 - exponent);
        ulong significand = rounded >> 3;
        ulong remainder = rounded & 7;
        if (context.Fpscr.RoundingMode == 0 && (remainder > 4 || (remainder == 4 && (significand & 1) != 0)))
            significand++;
        return (uint)FinishRoundedArithmetic(context, sign, 23, 127, exponent, significand, remainder != 0);
    }

    internal partial void Execute_i1111_nn01_1111_1101(Sh4Context context, uint opcode)
    {
        if (context.Fpscr.Pr)
            Execute_iNotImplemented(context, opcode);
        int n = GetN(opcode) & 0xC;
        Span<uint> results = stackalloc uint[4];
        if (!TryCalculateTransform(context, context.FloatingRegisters.Slice(n, 4),
            context.ExtendedFloatingRegisters, results, out Sh4FpuCause causes))
        {
            for (int row = 0; row < 4; row++)
            {
                results[row] = CalculateInnerProduct(context, context.FloatingRegisters.Slice(n, 4),
                    context.ExtendedFloatingRegisters[row..], 4, out Sh4FpuCause rowCauses);
                causes |= rowCauses;
            }
        }
        PublishFpuCauses(context, causes, context.Fpscr.EnableInvalidOperation || context.Fpscr.EnableOverflow
            || context.Fpscr.EnableUnderflow || context.Fpscr.EnableInexact);
        for (int row = 0; row < 4; row++)
            context.FloatingBits(n + row) = results[row];
#if RML_DYNAREC_COUNTERS
        context.ObserveTransformOutput?.Invoke();
#endif
    }
    private static void Unimplemented(string operation) =>
        Trace.TraceWarning($"Unimplemented SH4 FPU op: {operation}");
}
