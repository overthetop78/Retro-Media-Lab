namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

internal sealed record GameInputControlDescriptor(GameInputControlType Type, int Index, GameInputLabel Label, GameInputSwitchKind SwitchKind = GameInputSwitchKind.Unknown, IReadOnlyList<GameInputLabel>? SwitchLabels = null);
