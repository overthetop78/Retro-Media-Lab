namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

internal sealed record GameInputDeviceDescriptor(
    string Id,
    string ProductName,
    string GameInputDisplayName,
    string PnpPath,
    ushort VendorId,
    ushort ProductId,
    ushort RevisionNumber,
    GameInputVersion HardwareVersion,
    GameInputVersion FirmwareVersion,
    string DeviceRootId,
    Guid ContainerId,
    GameInputDeviceFamily Family,
    GameInputUsage Usage,
    GameInputKind SupportedInput,
    GameInputRumbleMotors RumbleMotors,
    GameInputSystemButtons SystemButtons,
    string Manufacturer,
    IReadOnlyList<string> WindowsIdentityChain,
    IReadOnlyList<GameInputControlDescriptor> Controls,
    GameInputStandardCapabilities StandardCapabilities,
    IReadOnlyList<GameInputForceFeedbackMotorDescriptor> ForceFeedbackMotors,
    IReadOnlyList<GameInputRawReportDescriptor> InputReports,
    IReadOnlyList<GameInputRawReportDescriptor> OutputReports,
    bool HasHaptics,
    string HapticAudioEndpointId,
    IReadOnlyList<Guid> HapticLocations)
{
    internal string VidPid => $"{VendorId:X4}:{ProductId:X4}";
    internal GameInputDeviceStatus Status { get; init; }
}
