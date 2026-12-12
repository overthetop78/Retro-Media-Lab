namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

internal sealed record GameInputForceFeedbackMotorDescriptor(int Index, GameInputFeedbackAxes SupportedAxes, IReadOnlyList<GameInputForceFeedbackEffectKind> SupportedEffects, bool PoweredOn);
