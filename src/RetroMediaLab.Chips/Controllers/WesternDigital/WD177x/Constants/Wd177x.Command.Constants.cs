namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants;

internal static partial class Wd177xConstants
{
    public const byte FirstDataCommand = 0x80;
    public const byte CommandGroupMask = 0xe0;
    public const byte RestoreCommand = 0x00;
    public const byte SeekCommand = 0x10;
    public const byte StepInCommand = 0x40;
    public const byte StepOutCommand = 0x60;
    public const byte WriteSectorCommand = 0xa0;
    public const byte ReadAddressCommand = 0xc0;
    public const byte TrackCommandGroup = 0xe0;
    public const byte ReadTrackCommand = 0xe0;
    public const byte WriteTrackCommand = 0xf0;
    public const byte DisablePrecompensation = 2;
    public const byte DisableSpinUp = 8;
    public const byte VerifyFlag = 4;
    public const byte UpdateTrackFlag = 0x10;
    public const byte MultiSectorFlag = 0x10;
    public const byte DeletedDataFlag = 1;
    public const byte StepRateMask = 3;
    public const byte CommandMask = 0xf0;
    public const byte ForceInterruptCommand = 0xd0;
    public const byte ForceConditionMask = 0x0f;
    public const byte InterruptOnIndex = 4;
    public const byte InterruptImmediate = 8;
    public const byte SettleFlag = 4;
}
