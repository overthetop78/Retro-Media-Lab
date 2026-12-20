using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

/// <summary>
/// Calcul CRC-16 du contrôleur, polynôme 0x1021,
/// bit de poids fort traité en premier.
/// </summary>
internal static class Wd177xCrc
{
    internal static ushort AddBit(ushort crc, bool data)
    {
        var feedback = ((crc & Wd177xConstants.CrcHighBit) != 0) != data;

        return unchecked((ushort)(
            (crc << 1) ^
            (feedback ? Wd177xConstants.CrcPolynomial : 0)));
    }

    internal static ushort Add(ushort crc, byte value)
    {
        var folded = (crc >> Wd177xConstants.BitsPerByte) ^ value;

        folded ^= folded >> Wd177xConstants.CrcFoldShift;

        return unchecked((ushort)(
            (crc << Wd177xConstants.BitsPerByte)
            ^ (folded << Wd177xConstants.CrcUpperShift)
            ^ (folded << Wd177xConstants.CrcMiddleShift)
            ^ folded));
    }
}
