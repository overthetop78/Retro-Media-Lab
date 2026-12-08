namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void Divide(bool wide)
    {
        if ((_io[0x91] & 4) != 0) return;
        int divisor = (int)Io32(0x100);
        uint low = Io32(wide ? 0x114 : 0x104);
        long dividend = wide ? unchecked((long)((ulong)Io32(0x110) << 32 | low)) : (int)low;
        bool overflow;
        uint quotient, remainder;
        if (!wide && divisor == 0)
        {
            overflow = true;
            remainder = unchecked((uint)((int)low >> 29));
            quotient = (_io[0x10b] & 2) != 0
                ? unchecked((low << 3) | ((uint)(~(int)low >> 31) & 7))
                : 0x7fffffffu + ((int)low < 0 ? 1u : 0u);
        }
        else if (!wide && divisor == -1 && low == 0x80000000)
        {
            // Mednafen's SH7095 special case, not CLR signed division overflow.
            overflow = false; quotient = 0x80000000; remainder = 0;
        }
        else if (!wide)
        {
            overflow = false;
            quotient = unchecked((uint)((int)low / divisor));
            remainder = unchecked((uint)((int)low % divisor));
        }
        else
        {
            bool early = divisor == 0 || dividend == long.MinValue && divisor == -1;
            long result = early ? 0 : dividend / divisor;
            bool negativeExactLimit = result == 2147483648L && divisor < 0 && dividend % divisor == 0;
            overflow = early || !negativeExactLimit && (result < -2147483647L || result > 2147483647L);
            if (overflow)
            {
                ulong partial = GetPartialDivisionResult(unchecked((ulong)dividend), unchecked((uint)divisor));
                remainder = (uint)(partial >> 32);
                quotient = (_io[0x10b] & 2) != 0 ? (uint)partial
                    : 0x7fffffffu + (((int)(dividend >> 32) ^ divisor) < 0 ? 1u : 0u);
            }
            else { quotient = unchecked((uint)result); remainder = unchecked((uint)(dividend % divisor)); }
        }
        _divisionQuotient = quotient; _divisionRemainder = remainder; _divisionOverflow = overflow;
        _divisionCompletesAt = Ticks + (overflow ? 6UL : 39UL);
        SchedulePeripheralEvent();
    }

    private static ulong GetPartialDivisionResult(ulong dividend, uint divisor)
    {
        unchecked
        {
            ulong shifted = (ulong)divisor << 32;
            bool m = (divisor >> 31) != 0, q = (dividend >> 63) != 0;
            for (int i = 0; i < 3; i++)
            {
                dividend = q == m ? dividend - shifted : dividend + shifted;
                q = (dividend >> 63) != 0;
                dividend = dividend << 1 | (q == m ? 1UL : 0UL);
            }
            return dividend;
        }
    }
}
