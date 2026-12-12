using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using RetroMediaLab.App.Contracts.Services.Input;
using RetroMediaLab.App.Functions.Input.Controllers;
using RetroMediaLab.App.Functions.Input.Keyboard;
using RetroMediaLab.Emulation;
using System.Runtime.InteropServices;
using System.Windows.Input;

namespace RetroMediaLab.App.Services.Input.GameInput;

internal static class GameInputPhysicalInputReader
{
    internal static GameInputPhysicalState Read(
        IGameInput? gameInput,
        IReadOnlyCollection<GameInputDeviceEntry> devices,
        IDictionary<string, GameInputMouseState> previousMouse,
        Func<GameInputDeviceEntry, EmulationControllerState> readController,
        Func<Exception, bool> isInteropFailure,
        Action<object?> release)
    {
        var keys = new HashSet<EmulationKey>();
        var deltaX = 0L;
        var deltaY = 0L;
        var wheelX = 0L;
        var wheelY = 0L;
        var mouseButtons = (GameInputMouseButtons)0;
        var pointers = new List<EmulationPointerState>();
        foreach (var entry in devices)
        {
            if ((entry.InputKinds & GameInputKind.Keyboard) != 0)
                ReadKeyboard(gameInput, entry, keys, isInteropFailure, release);
            if ((entry.InputKinds & GameInputKind.Mouse) != 0)
            {
                long x = 0, y = 0, wx = 0, wy = 0;
                var buttons = (GameInputMouseButtons)0;
                ReadMouse(gameInput, entry, previousMouse, ref x, ref y, ref wx, ref wy, ref buttons, isInteropFailure, release);
                pointers.Add(new EmulationPointerState(Clamp(x), Clamp(y), Clamp(wy),
                    buttons.HasFlag(GameInputMouseButtons.Left), buttons.HasFlag(GameInputMouseButtons.Right),
                    buttons.HasFlag(GameInputMouseButtons.Middle), buttons.HasFlag(GameInputMouseButtons.Button4),
                    buttons.HasFlag(GameInputMouseButtons.Button5), Clamp(wx)) { DeviceId = entry.Id });
                deltaX += x; deltaY += y; wheelX += wx; wheelY += wy; mouseButtons |= buttons;
            }
        }

        var pointer = new EmulationPointerState(Clamp(deltaX), Clamp(deltaY), Clamp(wheelY),
            mouseButtons.HasFlag(GameInputMouseButtons.Left),
            mouseButtons.HasFlag(GameInputMouseButtons.Right),
            mouseButtons.HasFlag(GameInputMouseButtons.Middle),
            mouseButtons.HasFlag(GameInputMouseButtons.Button4),
            mouseButtons.HasFlag(GameInputMouseButtons.Button5), Clamp(wheelX));
        var controllers = devices.Where(entry => entry.IsController).OrderBy(entry => entry.Id, StringComparer.Ordinal).ToArray();
        var descriptors = controllers.Select(entry => entry.Descriptor).ToArray();
        var controllerStates = controllers.Select(readController).Concat(RawGameControllerFallback.ReadAll(descriptors)).Select(ControllerAnalogDeadZoneFunctions.ApplyConfigured).ToArray();
        return new GameInputPhysicalState(keys, pointer, controllerStates) { Pointers = pointers };
    }

    private static unsafe void ReadKeyboard(IGameInput? gameInput, GameInputDeviceEntry entry, HashSet<EmulationKey> keys, Func<Exception, bool> isInteropFailure, Action<object?> release)
    {
        if (gameInput is null) return;
        IGameInputReading? reading = null;
        try
        {
            if (gameInput.GetCurrentReading(GameInputKind.Keyboard, entry.DevicePointer, out reading) < 0 ||
                reading is null) return;
            var count = checked((int)reading.GetKeyCount());
            var states = new GameInputKeyState[count];
            fixed (GameInputKeyState* pointer = states)
                reading.GetKeyState((uint)count, (IntPtr)pointer);
            foreach (var state in states)
                if (EmulationKeyMapper.TryMap(KeyInterop.KeyFromVirtualKey(state.VirtualKey), out var key))
                    keys.Add(key);
        }
        catch (Exception exception) when (isInteropFailure(exception)) { }
        finally { release(reading); }
    }

    private static void ReadMouse(
        IGameInput? gameInput,
        GameInputDeviceEntry entry,
        IDictionary<string, GameInputMouseState> previousMouse,
        ref long deltaX,
        ref long deltaY,
        ref long wheelX,
        ref long wheelY,
        ref GameInputMouseButtons buttons,
        Func<Exception, bool> isInteropFailure,
        Action<object?> release)
    {
        if (gameInput is null) return;
        IGameInputReading? reading = null;
        try
        {
            if (gameInput.GetCurrentReading(GameInputKind.Mouse, entry.DevicePointer, out reading) < 0 ||
                reading is null || !reading.GetMouseState(out var state)) return;
            buttons |= state.Buttons;
            if (previousMouse.TryGetValue(entry.Id, out var previous))
            {
                deltaX += state.PositionX - previous.PositionX;
                deltaY += state.PositionY - previous.PositionY;
                wheelX += state.WheelX - previous.WheelX;
                wheelY += state.WheelY - previous.WheelY;
            }
            previousMouse[entry.Id] = state;
        }
        catch (Exception exception) when (isInteropFailure(exception)) { }
        finally { release(reading); }
    }

    private static int Clamp(long value) => (int)Math.Clamp(value, int.MinValue, int.MaxValue);
}
