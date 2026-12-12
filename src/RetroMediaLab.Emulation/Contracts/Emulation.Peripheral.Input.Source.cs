namespace RetroMediaLab.Emulation.Contracts;

public readonly record struct EmulationPeripheralInputSource(
    EmulationPeripheralInputSourceKind Kind,
    EmulationKey Key = EmulationKey.Unknown,
    string? DeviceId = null,
    string? ControlId = null,
    string? AxisControlId = null,
    int AxisDirection = 0,
    bool IsGenericAxis = false);

