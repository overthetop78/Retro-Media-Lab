namespace RetroMediaLab.App.Services.Input.GameInput;

internal sealed record GameInputControlValue(GameInputControlType Type, int Index, GameInputLabel Label, float Value, GameInputSwitchPosition SwitchPosition = GameInputSwitchPosition.Center)
{
    internal bool IsPressed => Type == GameInputControlType.Button && Value >= .5f;
}
