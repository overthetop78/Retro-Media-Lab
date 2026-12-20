using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Functions.ErrorCode;

/// <summary>Registre CRC-CCITT du contrôleur, DATA MSB en premier.</summary>
internal static partial class Upd765Crc
{
    internal static ushort AddBit(ushort crc, bool data)
    {
        var feedback = ((crc & Upd765Constants.CrcHighBit) != 0) != data;
        return (ushort)(crc << 1 ^ (feedback ? Upd765Constants.CrcPolynomial : 0));
    }

    internal static ushort Add(ushort crc, byte value)
    {
        var folded = (crc >> Upd765Constants.BitsPerByte) ^ value;
        folded ^= folded >> Upd765Constants.CrcFoldNibbleShift;
        return (ushort)((crc << Upd765Constants.BitsPerByte) ^ (folded << Upd765Constants.CrcFoldHighShift)
            ^ (folded << Upd765Constants.CrcFoldMiddleShift) ^ folded);
    }
}
