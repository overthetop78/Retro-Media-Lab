namespace RetroMediaLab.App.Services.Input.GameInput;

internal sealed record GameInputForceFeedbackMotorDescriptor(int Index, GameInputFeedbackAxes SupportedAxes, IReadOnlyList<GameInputForceFeedbackEffectKind> SupportedEffects, bool PoweredOn);
