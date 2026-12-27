namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants;

internal static partial class Hd63463Constants
{
    public const int DataBitsPerSecond = 5000000;

    public const int DefaultRotationsPerMinute = 3600;

    public const int SecondsPerMinute = 60;

    public const int Gap1Parameter = 9;

    public const int Gap2Parameter = 10;

    public const int Gap3Parameter = 11;

    public const int Gap1ExtraBytes = 6;

    public const int Gap2ExtraBytes = 3;

    public const int Gap3ExtraBytes = 3;

    public const int AddressMarkBytes = 1;

    public const int DataMarkBytes = 1;

    public const int IncludedAddressMarkPadBytes = 3;

    public const int ExcludedAddressMarkPadBytes = 2;
    public const int ByteAngleDivisor = DataBitsPerSecond / (ByteBits * DefaultSpeedPercent);
    public const int IdentifierAndDataFieldCount = 2;
}
