namespace RetroMediaLab.Chips.Common.Diagnostics;

public sealed class ChipException : Exception
{
    public ChipError Error { get; }
    public string Component { get; }
    public string? Parameter { get; }
    public object? Value { get; }

    public ChipException(ChipError error, string component, string? parameter = null, object? value = null)
        : base(GetIdentifier(error))
    {
        Error = error;
        Component = component;
        Parameter = parameter;
        Value = value;
    }

    private static string GetIdentifier(ChipError error) => error switch
    {
        ChipError.InvalidRegister => ChipErrorIdentifiers.InvalidRegister,
        ChipError.InvalidDmaAddress => ChipErrorIdentifiers.InvalidDmaAddress,
        ChipError.FifoOverflow => ChipErrorIdentifiers.FifoOverflow,
        ChipError.InvalidContext => ChipErrorIdentifiers.InvalidContext,
        ChipError.BufferTooSmall => ChipErrorIdentifiers.BufferTooSmall,
        ChipError.OperationInProgress => ChipErrorIdentifiers.OperationInProgress,
        ChipError.UnsupportedFormat => ChipErrorIdentifiers.UnsupportedFormat,
        ChipError.CrcMismatch => ChipErrorIdentifiers.CrcMismatch,
        _ => ChipErrorIdentifiers.InvalidConfiguration
    };
}
