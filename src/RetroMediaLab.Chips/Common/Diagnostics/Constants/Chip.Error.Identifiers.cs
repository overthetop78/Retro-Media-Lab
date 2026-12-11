namespace RetroMediaLab.Chips.Common.Diagnostics;

public static class ChipErrorIdentifiers
{
    public const string InvalidConfiguration = nameof(ChipError.InvalidConfiguration);
    public const string InvalidRegister = nameof(ChipError.InvalidRegister);
    public const string InvalidDmaAddress = nameof(ChipError.InvalidDmaAddress);
    public const string FifoOverflow = nameof(ChipError.FifoOverflow);
    public const string InvalidContext = nameof(ChipError.InvalidContext);
    public const string BufferTooSmall = nameof(ChipError.BufferTooSmall);
    public const string OperationInProgress = nameof(ChipError.OperationInProgress);
    public const string UnsupportedFormat = nameof(ChipError.UnsupportedFormat);
    public const string CrcMismatch = nameof(ChipError.CrcMismatch);

    internal static string Get(ChipError error) => error switch
    {
        ChipError.InvalidRegister => InvalidRegister,
        ChipError.InvalidDmaAddress => InvalidDmaAddress,
        ChipError.FifoOverflow => FifoOverflow,
        ChipError.InvalidContext => InvalidContext,
        ChipError.BufferTooSmall => BufferTooSmall,
        ChipError.OperationInProgress => OperationInProgress,
        ChipError.UnsupportedFormat => UnsupportedFormat,
        ChipError.CrcMismatch => CrcMismatch,
        _ => InvalidConfiguration
    };
}
