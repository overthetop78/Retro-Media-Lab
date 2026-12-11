namespace RetroMediaLab.Chips.Common.Diagnostics;

public sealed class ChipException : Exception
{
    public ChipError Error { get; }
    public string Component { get; }
    public string? Parameter { get; }
    public object? Value { get; }

    public ChipException(ChipError error, string component, string? parameter = null, object? value = null)
        : base(ChipErrorIdentifiers.Get(error))
    {
        Error = error;
        Component = component;
        Parameter = parameter;
        Value = value;
    }
}
