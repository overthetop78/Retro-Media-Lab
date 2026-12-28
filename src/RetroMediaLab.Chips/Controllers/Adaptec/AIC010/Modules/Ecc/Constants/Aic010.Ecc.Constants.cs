using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Constants;

/// <summary>Contrôle et taps ECC AIC-010, description constructeur Rev B, pages 13–15.</summary>
internal static class Aic010EccConstants
{
    internal const int StateVersion = 1;
    internal const int FirstPolynomialRegister = Aic010RegisterConstants.FirstPolynomial;
    internal const int LastPolynomialRegister = Aic010RegisterConstants.LastPolynomial;
    internal const int BitsPerByte = 8;
    internal const int HighByteShift = 24;
    internal const int MiddleByteShift = 16;
    internal const uint HighBit = 0x80000000;
    internal const uint LowSyndromeMask = 0x0001ffff;
    internal const uint PolynomialTapMask = 0x7fffffff;
    internal const byte SerialInput = 0x01;
    internal const byte Shift = 0x02;
    internal const byte DisableFeedback = 0x04;
    internal const byte Clear = 0x08;
    internal const byte SectorBranch = 0x10;
    internal const byte Reset = 0x20;
    internal const byte LengthMask = 0xc0;
    internal const byte Length16 = 0x00;
    internal const byte Length24 = 0x40;
    internal const byte UndocumentedLength = 0x80;
    internal const byte Length32 = 0xc0;
    internal const uint Mask16 = 0xffff0000;
    internal const uint Mask24 = 0xffffff00;
    internal const uint Mask32 = uint.MaxValue;
    internal const int LowBit16 = 16;
    internal const int LowBit24 = 8;
    internal const int LowBit32 = 0;
}
