namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants;

internal static partial class Hd63463Constants
{
    public const byte Busy = 0x80;

    public const byte ParameterReject = 0x40;

    public const byte CommandEnd = 0x20;

    public const byte SeekEnd = 0x10;

    public const byte DriveError = 0x08;

    public const byte AbnormalEnd = 0x04;

    public const byte InterruptMask = CommandEnd | SeekEnd | DriveError;

    public const byte Polling = 0x02;
}
