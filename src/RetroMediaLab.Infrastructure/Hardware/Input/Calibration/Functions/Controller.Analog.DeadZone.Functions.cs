namespace RetroMediaLab.Infrastructure.Hardware.Input.Calibration;

internal static class ControllerAnalogDeadZoneFunctions
{
    internal static (float X, float Y) ApplyStick(float x, float y, ControllerAnalogDeadZoneProfile profile)
    {
        x = Math.Clamp(x, -1f, 1f);
        y = Math.Clamp(y, -1f, 1f);
        var magnitude = MathF.Sqrt(x * x + y * y);
        var inner = profile.StickPercent / 100f;
        if (magnitude <= inner || magnitude <= float.Epsilon) return (0f, 0f);
        var outer = profile.OuterPercent / 100f;
        var usable = Math.Max(.001f, 1f - inner - outer);
        var scaledMagnitude = Math.Clamp((magnitude - inner) / usable, 0f, 1f);
        var scale = scaledMagnitude / magnitude;
        return (Math.Clamp(x * scale, -1f, 1f), Math.Clamp(y * scale, -1f, 1f));
    }

    internal static float ApplyTrigger(float value, int deadZonePercent)
    {
        value = Math.Clamp(value, 0f, 1f);
        var deadZone = deadZonePercent / 100f;
        return value <= deadZone + .0001f ? 0f : Math.Clamp((value - deadZone) / (1f - deadZone), 0f, 1f);
    }

}
