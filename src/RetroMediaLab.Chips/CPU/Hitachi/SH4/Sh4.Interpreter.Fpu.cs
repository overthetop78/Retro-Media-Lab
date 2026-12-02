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
        ulong result = (opcode & 15) == 2
            ? MultiplyFloatingBits(context, left, right, fractionBits, bias)
            : AddFloatingBits(context, left, right, fractionBits, bias, subtract: (opcode & 1) != 0);
        if (wide)
            WriteDoubleBits(context, GetN(opcode), result);
        else
            context.FloatingBits(GetN(opcode)) = (uint)result;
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
            var (q, r) = UInt128.DivRem((UInt128)numerator << shift, divisor);
            significand = (ulong)q;
            ulong twiceRemainder = (ulong)r * 2;
            inexact = r != 0;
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
        int n = GetN(opcode);
        if (!context.Fpscr.Pr)
        {
            context.FloatingRegister(n) = 1f / MathF.Sqrt(context.FloatingRegister(n));
            context.FloatingRegister(n) = Sh4FloatingPoint.FixNaN(context.FloatingRegister(n));
        }
        else
            Unimplemented("FSRRA : Double precision mode");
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
        if (!context.Fpscr.Pr)
        {
            double idp = (double)context.FloatingRegisters[n + 0] * context.FloatingRegisters[m + 0];
            idp += (double)context.FloatingRegisters[n + 1] * context.FloatingRegisters[m + 1];
            idp += (double)context.FloatingRegisters[n + 2] * context.FloatingRegisters[m + 2];
            idp += (double)context.FloatingRegisters[n + 3] * context.FloatingRegisters[m + 3];

            context.FloatingRegisters[n + 3] = Sh4FloatingPoint.FixNaN((float)idp);
        }
        else {
            Unimplemented("FIPR with FPSCR.PR=1");
        }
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
        if (!context.Fpscr.Pr)
        {
            int n = GetN(opcode);
            int m = GetM(opcode);

            context.FloatingRegister(n) = MathF.FusedMultiplyAdd(context.FloatingRegister(0), context.FloatingRegister(m), context.FloatingRegister(n));
            context.FloatingRegister(n) = Sh4FloatingPoint.FixNaN(context.FloatingRegister(n));
        }
        else
        {
            Unimplemented("fmac <DREG_0>,<DREG_M>,<DREG_N>");
        }
    }

    internal partial void Execute_i1111_nn01_1111_1101(Sh4Context context, uint opcode)
    {

        int n = GetN(opcode) & 0xC;

        if (!context.Fpscr.Pr)
        {
            double v1 = (double)context.ExtendedFloatingRegisters[0]  * context.FloatingRegisters[n + 0] +
                        (double)context.ExtendedFloatingRegisters[4]  * context.FloatingRegisters[n + 1] +
                        (double)context.ExtendedFloatingRegisters[8]  * context.FloatingRegisters[n + 2] +
                        (double)context.ExtendedFloatingRegisters[12] * context.FloatingRegisters[n + 3];

            double v2 = (double)context.ExtendedFloatingRegisters[1]  * context.FloatingRegisters[n + 0] +
                        (double)context.ExtendedFloatingRegisters[5]  * context.FloatingRegisters[n + 1] +
                        (double)context.ExtendedFloatingRegisters[9]  * context.FloatingRegisters[n + 2] +
                        (double)context.ExtendedFloatingRegisters[13] * context.FloatingRegisters[n + 3];

            double v3 = (double)context.ExtendedFloatingRegisters[2]  * context.FloatingRegisters[n + 0] +
                        (double)context.ExtendedFloatingRegisters[6]  * context.FloatingRegisters[n + 1] +
                        (double)context.ExtendedFloatingRegisters[10] * context.FloatingRegisters[n + 2] +
                        (double)context.ExtendedFloatingRegisters[14] * context.FloatingRegisters[n + 3];

            double v4 = (double)context.ExtendedFloatingRegisters[3]  * context.FloatingRegisters[n + 0] +
                        (double)context.ExtendedFloatingRegisters[7]  * context.FloatingRegisters[n + 1] +
                        (double)context.ExtendedFloatingRegisters[11] * context.FloatingRegisters[n + 2] +
                        (double)context.ExtendedFloatingRegisters[15] * context.FloatingRegisters[n + 3];

            context.FloatingRegisters[n + 0] = Sh4FloatingPoint.FixNaN((float)v1);
            context.FloatingRegisters[n + 1] = Sh4FloatingPoint.FixNaN((float)v2);
            context.FloatingRegisters[n + 2] = Sh4FloatingPoint.FixNaN((float)v3);
            context.FloatingRegisters[n + 3] = Sh4FloatingPoint.FixNaN((float)v4);
        }
        else {
            Unimplemented("FTRV with FPSCR.PR=1");
        }
    }

    private static void Unimplemented(string operation) =>
        Trace.TraceWarning($"Unimplemented SH4 FPU op: {operation}");
}
