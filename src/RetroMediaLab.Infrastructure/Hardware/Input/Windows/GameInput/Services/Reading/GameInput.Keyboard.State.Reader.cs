namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

internal static class GameInputKeyboardStateReader
{
    internal static unsafe GameInputKeyState[] Read(
        IGameInput? gameInput,
        GameInputDeviceEntry entry,
        Func<Exception, bool> isInteropFailure,
        Action<object?> release)
    {
        if (gameInput is null)
            return [];

        IGameInputReading? reading = null;

        try
        {
            if (gameInput.GetCurrentReading(
                    GameInputKind.Keyboard,
                    entry.DevicePointer,
                    out reading) < 0 ||
                reading is null)
                return [];

            var count = checked((int)reading.GetKeyCount());

            if (count == 0)
                return [];

            var states = new GameInputKeyState[count];

            fixed (GameInputKeyState* pointer = states)
            {
                reading.GetKeyState(
                    (uint)count,
                    (IntPtr)pointer);
            }

            return states;
        }
        catch (Exception exception)
            when (isInteropFailure(exception))
        {
            return [];
        }
        finally
        {
            release(reading);
        }
    }
}
