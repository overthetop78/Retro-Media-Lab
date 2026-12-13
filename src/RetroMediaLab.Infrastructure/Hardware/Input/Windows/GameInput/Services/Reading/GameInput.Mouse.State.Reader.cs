namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

internal static class GameInputMouseStateReader
{
    internal static bool TryRead(
        IGameInput? gameInput,
        GameInputDeviceEntry entry,
        out GameInputMouseState state,
        Func<Exception, bool> isInteropFailure,
        Action<object?> release)
    {
        state = default;

        if (gameInput is null)
            return false;

        IGameInputReading? reading = null;

        try
        {
            return gameInput.GetCurrentReading(
                       GameInputKind.Mouse,
                       entry.DevicePointer,
                       out reading) >= 0
                   && reading is not null
                   && reading.GetMouseState(out state);
        }
        catch (Exception exception)
            when (isInteropFailure(exception))
        {
            return false;
        }
        finally
        {
            release(reading);
        }
    }
}
