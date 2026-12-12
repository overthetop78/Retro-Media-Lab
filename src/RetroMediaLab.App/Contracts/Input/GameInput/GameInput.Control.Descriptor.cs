namespace RetroMediaLab.App.Services.Input.GameInput;

internal sealed record GameInputControlDescriptor(GameInputControlType Type, int Index, GameInputLabel Label, GameInputSwitchKind SwitchKind = GameInputSwitchKind.Unknown, IReadOnlyList<GameInputLabel>? SwitchLabels = null);
