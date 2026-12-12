namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

internal sealed record GameInputRawReportDescriptor(GameInputRawDeviceReportKind Kind, uint Id, uint Size);
