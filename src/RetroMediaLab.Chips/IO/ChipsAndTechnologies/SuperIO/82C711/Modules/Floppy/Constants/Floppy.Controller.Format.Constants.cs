

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants;

internal static partial class FloppyControllerConstants
{
    public const int IdFieldBytes = IdentifierBytes + CrcBytes;
    public const byte MfmGap = 0x4e;
    public const byte FmGap = 0xff;
    public const int Gap2FmBytes = 11;
    public const int Gap2MfmBytes = 22;
    public const int LeadFmBytes = 40;
    public const int LeadMfmBytes = 80;
    public const int Gap1FmBytes = 26;
    public const int Gap1MfmBytes = 50;
    public const int WriteTailBytes = 1;
    public const int ReadBlankFmBytes = 12;
    public const int ReadBlankMfmBytes = 24;
    public const int FormatCommandBytes = 6;
    public const int GapParameter = 7;
    public const int FormatSizeParameter = 2;
    public const int FormatCountParameter = 3;
    public const int FormatGapParameter = 4;
    public const int FormatFillParameter = 5;
    public const int IdentifierBytes = 4;
    public const int IdentifierCylinderOffset = 0;
    public const int IdentifierHeadOffset = 1;
    public const int IdentifierRecordOffset = 2;
    public const int IdentifierSizeOffset = 3;
    public const int FormatLeadFmBytes = 80;
    public const int FormatLeadMfmBytes = 162;
    public const int FormatAfterIdFmBytes = 20;
    public const int FormatAfterIdMfmBytes = 40;
    public const int FormatHeaderFmBytes = 7;
    public const int FormatHeaderMfmBytes = 16;
}
