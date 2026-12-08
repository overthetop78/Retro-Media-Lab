using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void Divide(bool wide)
    {
        if ((_io[0x91] & 4) != 0) return;
        long divisor = (int)Io32(C.DivisorRegister);
        long dividend = wide ? unchecked((long)((ulong)Io32(0x110) << 32 | Io32(0x114))) : (int)Io32(0x104);
        bool overflow = divisor == 0 || (dividend == long.MinValue && divisor == -1);
        long quotient = overflow ? (dividend < 0 ? int.MinValue : int.MaxValue) : dividend / divisor;
        long remainder = overflow ? dividend : dividend % divisor;
        overflow |= quotient > int.MaxValue || quotient < int.MinValue;
        if (overflow)
        {
            _io[0x10b] |= 1;
            bool negative = divisor == 0 ? dividend < 0 : (dividend < 0) != (divisor < 0);
            quotient = negative ? int.MinValue : int.MaxValue;
        }
        SetIo32(0x104, unchecked((uint)quotient)); SetIo32(0x114, unchecked((uint)quotient)); SetIo32(0x110, unchecked((uint)remainder));
        SetIo32(0x118, unchecked((uint)remainder)); SetIo32(0x11c, unchecked((uint)quotient));
    }
}
