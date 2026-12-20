using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

using static Sh4ShilOperation;

internal enum Sh4ShilOperation
{
    shop_mov32,
    shop_mov64,
    shop_jdyn,
    shop_jcond,
    shop_ifb,
    shop_readm,
    shop_writem,
    shop_sync_sr,
    shop_guard_sr,
    shop_sync_fpscr,
    shop_and,
    shop_or,
    shop_xor,
    shop_not,
    shop_add,
    shop_sub,
    shop_neg,
    shop_shl,
    shop_shr,
    shop_sar,
    shop_adc,
    shop_sbc,
    shop_negc,
    shop_ror,
    shop_rocl,
    shop_rocr,
    shop_swaplb,
    shop_shld,
    shop_shad,
    shop_ext_s8,
    shop_ext_s16,
    shop_mul_u16,
    shop_mul_s16,
    shop_mul_i32,
    shop_mul_u64,
    shop_mul_s64,
    shop_div32u,
    shop_div32s,
    shop_div32p2,
    shop_div1,
    shop_debug_3,
    shop_debug_1,
    shop_cvt_f2i_t,
    shop_cvt_i2f_n,
    shop_cvt_i2f_z,
    shop_pref,
    shop_test,
    shop_seteq,
    shop_setge,
    shop_setgt,
    shop_setae,
    shop_setab,
    shop_setpeq,
    shop_fadd,
    shop_fsub,
    shop_fmul,
    shop_fdiv,
    shop_fabs,
    shop_fneg,
    shop_fsqrt,
    shop_fipr,
    shop_ftrv,
    shop_fmac,
    shop_fsrra,
    shop_fsca,
    shop_fseteq,
    shop_fsetgt,
    shop_frswap,
    shop_xtrct,
    shop_illegal,
    shop_max
}

internal static unsafe class Sh4ShilCanonical
{
    private static readonly string[] Names =
    [
        "mov32",
        "mov64",
        "jdyn",
        "jcond",
        "ifb",
        "readm",
        "writem",
        "sync_sr",
        "guard_sr",
        "sync_fpscr",
        "and",
        "or",
        "xor",
        "not",
        "add",
        "sub",
        "neg",
        "shl",
        "shr",
        "sar",
        "adc",
        "sbc",
        "negc",
        "ror",
        "rocl",
        "rocr",
        "swaplb",
        "shld",
        "shad",
        "ext_s8",
        "ext_s16",
        "mul_u16",
        "mul_s16",
        "mul_i32",
        "mul_u64",
        "mul_s64",
        "div32u",
        "div32s",
        "div32p2",
        "div1",
        "debug_3",
        "debug_1",
        "cvt_f2i_t",
        "cvt_i2f_n",
        "cvt_i2f_z",
        "pref",
        "test",
        "seteq",
        "setge",
        "setgt",
        "setae",
        "setab",
        "setpeq",
        "fadd",
        "fsub",
        "fmul",
        "fdiv",
        "fabs",
        "fneg",
        "fsqrt",
        "fipr",
        "ftrv",
        "fmac",
        "fsrra",
        "fsca",
        "fseteq",
        "fsetgt",
        "frswap",
        "xtrct",
        "illegal",
    ];

    internal static string Name(Sh4ShilOperation operation) => Names[(int)operation];

    private static ulong Pack(uint low, uint high) => low | ((ulong)high << 32);

    private static float FixNaN(float value) => Sh4FloatingPoint.FixNaN(value);

    internal static void FscaNative(float* destination, uint angle)
    {
        float radians = (angle & 0xFFFF) / (65536.0f / 2) * 3.14159265f;
        destination[0] = MathF.Sin(radians);
        destination[1] = MathF.Cos(radians);
    }

    internal static uint Evaluate_and(uint left, uint right)
    {
        return left & right;
    }

    internal static uint Evaluate_or(uint left, uint right)
    {
        return left | right;
    }

    internal static uint Evaluate_xor(uint left, uint right)
    {
        return left ^ right;
    }

    internal static uint Evaluate_not(uint value)
    {
        return ~value;
    }

    internal static uint Evaluate_add(uint left, uint right)
    {
        return unchecked(left + right);
    }

    internal static uint Evaluate_sub(uint left, uint right)
    {
        return unchecked(left - right);
    }

    internal static uint Evaluate_neg(uint value)
    {
        return unchecked(0u - value);
    }

    internal static uint Evaluate_shl(uint value, uint shift)
    {
        return value << (int)shift;
    }

    internal static uint Evaluate_shr(uint value, uint shift)
    {
        return value >> (int)shift;
    }

    internal static uint Evaluate_sar(uint value, uint shift)
    {
        return unchecked((uint)((int)value >> (int)shift));
    }

    internal static ulong Evaluate_adc(uint left, uint right, uint carry)
    {
        return (ulong)left + right + carry;
    }

    internal static ulong Evaluate_sbc(uint left, uint right, uint carry)
    {
        ulong result = unchecked((ulong)left - right - carry);
        return Pack(unchecked((uint)result), (uint)(result >> 32) & 1);
    }

    internal static ulong Evaluate_negc(uint value, uint carry)
    {
        ulong result = unchecked(0UL - value - carry);
        return Pack(unchecked((uint)result), (uint)(result >> 32) & 1);
    }

    internal static uint Evaluate_ror(uint value, uint amount)
    {
        return (value >> (int)amount) | (value << unchecked((int)(32 - amount)));
    }

    internal static ulong Evaluate_rocl(uint value, uint carry)
    {
        return Pack((value << 1) | carry, value >> 31);
    }

    internal static ulong Evaluate_rocr(uint value, uint carry)
    {
        return Pack((value >> 1) | (carry << 31), value & 1);
    }

    internal static uint Evaluate_swaplb(uint value)
    {
        return (value & 0xFFFF0000) | ((value & 0xFF) << 8) | ((value >> 8) & 0xFF);
    }

    internal static uint Evaluate_shld(uint value, uint amount)
    {
        if ((int)amount >= 0)
            return value << (int)(amount & 31);
        return (amount & 31) == 0 ? 0 : value >> (int)((~amount & 31) + 1);
    }

    internal static uint Evaluate_shad(int value, uint amount)
    {
        if ((int)amount >= 0)
            return unchecked((uint)(value << (int)(amount & 31)));
        int shift = (amount & 31) == 0 ? 31 : (int)((~amount & 31) + 1);
        return unchecked((uint)(value >> shift));
    }

    internal static uint Evaluate_ext_s8(uint value)
    {
        return unchecked((uint)(sbyte)value);
    }

    internal static uint Evaluate_ext_s16(uint value)
    {
        return unchecked((uint)(short)value);
    }

    internal static uint Evaluate_mul_u16(uint left, uint right)
    {
        return unchecked((uint)((ushort)left * (ushort)right));
    }

    internal static uint Evaluate_mul_s16(uint left, uint right)
    {
        return unchecked((uint)((short)left * (short)right));
    }

    internal static uint Evaluate_mul_i32(uint left, uint right)
    {
        return unchecked(left * right);
    }

    internal static ulong Evaluate_mul_u64(uint left, uint right)
    {
        return (ulong)left * right;
    }

    internal static ulong Evaluate_mul_s64(uint left, uint right)
    {
        return unchecked((ulong)((long)(int)left * (int)right));
    }

    internal static ulong Evaluate_div32u(uint low, uint divisor, uint high)
    {
        ulong dividend = Pack(low, high);
        uint quotient = divisor == 0 ? 0 : (uint)(dividend / divisor);
        uint remainder = divisor == 0 ? low : (uint)(dividend % divisor);
        return Pack(quotient, remainder);
    }

    internal static ulong Evaluate_div32s(uint low, int divisor, int high)
    {
        long dividend = ((long)high << 32) | low;
        if (dividend < 0)
            dividend++;

        int quotient = divisor == 0 ? 0 : unchecked((int)(dividend / divisor));
        int remainder = unchecked((int)(dividend - quotient * divisor));
        if ((high ^ divisor) < 0)
            quotient--;
        else if (high < 0)
            remainder--;

        return Pack(unchecked((uint)quotient), unchecked((uint)remainder));
    }

    internal static uint Evaluate_div32p2(int remainder, int divisor, uint t)
    {
        if ((t & 0x80000000) == 0)
        {
            if ((t & 1) == 0)
                remainder -= divisor;
        }
        else
        {
            if (divisor > 0)
                remainder--;
            if ((t & 1) != 0)
                remainder += divisor;
        }
        return unchecked((uint)remainder);
    }

    internal static uint Evaluate_cvt_f2i_t(float value)
    {
        int result;
        if (value > 2147483520.0f)
        {
            result = int.MaxValue;
        }
        else if (RuntimeInformation.ProcessArchitecture is Architecture.X86 or Architecture.X64)
        {
            result = Sse.ConvertToInt32WithTruncation(Vector128.CreateScalar(value));
            if (result == int.MinValue && value > 0)
                result = int.MaxValue;
        }
        else
        {
            result = unchecked((int)value);
            if (float.IsNaN(value))
                result = int.MinValue;
        }
        return unchecked((uint)result);
    }

    internal static float Evaluate_cvt_i2f_n(uint value)
    {
        return unchecked((int)value);
    }

    internal static float Evaluate_cvt_i2f_z(uint value)
    {
        return unchecked((int)value);
    }

    internal static uint Evaluate_test(uint left, uint right)
    {
        return (left & right) == 0 ? 1u : 0u;
    }

    internal static uint Evaluate_seteq(uint left, uint right)
    {
        return left == right ? 1u : 0u;
    }

    internal static uint Evaluate_setge(uint left, uint right)
    {
        return (int)left >= (int)right ? 1u : 0u;
    }

    internal static uint Evaluate_setgt(uint left, uint right)
    {
        return (int)left > (int)right ? 1u : 0u;
    }

    internal static uint Evaluate_setae(uint left, uint right)
    {
        return left >= right ? 1u : 0u;
    }

    internal static uint Evaluate_setab(uint left, uint right)
    {
        return left > right ? 1u : 0u;
    }

    internal static uint Evaluate_setpeq(uint left, uint right)
    {
        uint difference = left ^ right;
        return (difference & 0xFF000000) != 0 && (difference & 0x00FF0000) != 0
            && (difference & 0x0000FF00) != 0 && (difference & 0x000000FF) != 0 ? 0u : 1u;
    }

    internal static float Evaluate_fadd(float left, float right)
    {
        return FixNaN(left + right);
    }

    internal static float Evaluate_fsub(float left, float right)
    {
        return FixNaN(left - right);
    }

    internal static float Evaluate_fmul(float left, float right)
    {
        return FixNaN(left * right);
    }

    internal static float Evaluate_fdiv(float left, float right)
    {
        return FixNaN(left / right);
    }

    internal static float Evaluate_fabs(float value)
    {
        return MathF.Abs(value);
    }

    internal static float Evaluate_fneg(float value)
    {
        return -value;
    }

    internal static float Evaluate_fsqrt(float value)
    {
        return MathF.Sqrt(value);
    }

    internal static float Evaluate_fmac(float destination, float first, float second)
    {
        return FixNaN(MathF.FusedMultiplyAdd(first, second, destination));
    }

    internal static float Evaluate_fsrra(float value)
    {
        return 1f / MathF.Sqrt(value);
    }

    internal static void Evaluate_fsca(float* destination, uint angle)
    {
        int index = (int)(angle & 0xFFFF);
        (destination[0], destination[1]) = Sh4FscaTable.GetPair(index);
    }

    internal static uint Evaluate_fseteq(float left, float right)
    {
        return left == right ? 1u : 0u;
    }

    internal static uint Evaluate_fsetgt(float left, float right)
    {
        return left > right ? 1u : 0u;
    }

    internal static uint Evaluate_xtrct(uint left, uint right)
    {
        return (left >> 16) | (right << 16);
    }

}
