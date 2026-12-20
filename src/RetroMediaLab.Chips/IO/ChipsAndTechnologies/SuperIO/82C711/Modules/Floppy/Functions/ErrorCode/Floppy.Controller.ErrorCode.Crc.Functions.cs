using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Functions.ErrorCode;

/// <summary>Registre CRC-CCITT du contrôleur, DATA MSB en premier.</summary>
internal static partial class FloppyControllerCrc
{
    internal static ushort AddBit(ushort crc, bool data)
    {
        var feedback = ((crc & FloppyConstants.CrcHighBit) != 0) != data;
        return (ushort)(crc << 1 ^ (feedback ? FloppyConstants.CrcPolynomial : 0));
    }

    internal static ushort Add(ushort crc, byte value)
    {
        var folded = (crc >> FloppyConstants.BitsPerByte) ^ value;
        folded ^= folded >> FloppyConstants.CrcFoldNibbleShift;
        return (ushort)((crc << FloppyConstants.BitsPerByte) ^ (folded << FloppyConstants.CrcFoldHighShift)
            ^ (folded << FloppyConstants.CrcFoldMiddleShift) ^ folded);
    }
}
