namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants;

internal static partial class Hd63463Constants
{
    public const int IdentifierParameterLength = 6;

    public const int IdentifierBytes = 4;

    public const int IdentifierOffsetParameter = 3;

    public const int IdentifierCountParameter = 5;

    public const int PhysicalHeadParameter = 1;

    public const int MaximumTrackIdentifiers = BufferCount * SectorBytes / IdentifierBytes;
}
