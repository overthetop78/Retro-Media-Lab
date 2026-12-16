using C = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

/// <summary>
/// Calcul CRC-16 du contrôleur, polynôme 0x1021,
/// bit de poids fort traité en premier.
/// </summary>
internal static class Wd177xCrc
{
    internal static ushort AddBit(ushort crc, bool data)
    {
        var feedback = ((crc & C.CrcHighBit) != 0) != data;

        return unchecked((ushort)(
            (crc << 1) ^
            (feedback ? C.CrcPolynomial : 0)));
    }

    internal static ushort Add(ushort crc, byte value)
    {
        var folded = (crc >> C.BitsPerByte) ^ value;

        folded ^= folded >> C.CrcFoldShift;

        return unchecked((ushort)(
            (crc << C.BitsPerByte)
            ^ (folded << C.CrcUpperShift)
            ^ (folded << C.CrcMiddleShift)
            ^ folded));
    }
}
