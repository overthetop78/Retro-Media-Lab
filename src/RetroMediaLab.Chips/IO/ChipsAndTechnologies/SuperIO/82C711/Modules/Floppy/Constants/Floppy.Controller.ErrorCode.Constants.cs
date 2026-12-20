

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants;

internal static partial class FloppyControllerConstants
{
    public const ushort MfmSyncCrc = 0xcdb4;

    public const byte MissingDataMark = 0x01;
    public const byte MissingAddressMark = 0x01;
    public const byte WriteProtected = 0x02;
    public const byte NoData = 0x04;
    public const byte Overrun = 0x10;
    public const byte DataError = 0x20;
    public const byte EndOfCylinder = 0x80;
    public const byte BadCylinder = 0x02;
    public const byte WrongCylinder = 0x10;
    public const byte DataFieldError = 0x20;
    public const byte ControlMark = 0x40;
    public const int CrcBytes = 2;
    public const ushort CrcHighBit = 0x8000;
    public const ushort CrcPolynomial = 0x1021;
    public const int CrcFoldNibbleShift = 4;
    public const int CrcFoldHighShift = 12;
    public const int CrcFoldMiddleShift = 5;
    public const ushort CrcInitial = 0xffff;
}
