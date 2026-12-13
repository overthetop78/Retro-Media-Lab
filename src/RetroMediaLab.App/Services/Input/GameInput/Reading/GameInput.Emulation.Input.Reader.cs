using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using RetroMediaLab.App.Contracts.Services.Input;
using RetroMediaLab.App.Functions.Input.Keyboard;
using RetroMediaLab.Emulation;
using System.Windows.Input;

namespace RetroMediaLab.App.Services.Input.GameInput;

internal static class GameInputEmulationInputReader
{
    internal static GameInputPhysicalState Read(
        GameInputPhysicalInputState state,
        IReadOnlyList<EmulationControllerState> controllers)
    {
        var keys = new HashSet<EmulationKey>();
        foreach (var keyState in state.Keys)
            if (EmulationKeyMapper.TryMap(KeyInterop.KeyFromVirtualKey(keyState.VirtualKey), out var key)) keys.Add(key);
        long deltaX = 0, deltaY = 0, wheelX = 0, wheelY = 0;
        var mouseButtons = GameInputMouseButtons.None;
        var pointers = new List<EmulationPointerState>();
        foreach (var mouse in state.Mice)
        {
            pointers.Add(new EmulationPointerState(Clamp(mouse.DeltaX), Clamp(mouse.DeltaY), Clamp(mouse.WheelY),
                mouse.Buttons.HasFlag(GameInputMouseButtons.Left), mouse.Buttons.HasFlag(GameInputMouseButtons.Right),
                mouse.Buttons.HasFlag(GameInputMouseButtons.Middle), mouse.Buttons.HasFlag(GameInputMouseButtons.Button4),
                mouse.Buttons.HasFlag(GameInputMouseButtons.Button5), Clamp(mouse.WheelX)) { DeviceId = mouse.DeviceId });
            deltaX += mouse.DeltaX;
            deltaY += mouse.DeltaY;
            wheelX += mouse.WheelX;
            wheelY += mouse.WheelY;
            mouseButtons |= mouse.Buttons;
        }
        var pointer = new EmulationPointerState(Clamp(deltaX), Clamp(deltaY), Clamp(wheelY),
            mouseButtons.HasFlag(GameInputMouseButtons.Left), mouseButtons.HasFlag(GameInputMouseButtons.Right),
            mouseButtons.HasFlag(GameInputMouseButtons.Middle), mouseButtons.HasFlag(GameInputMouseButtons.Button4),
            mouseButtons.HasFlag(GameInputMouseButtons.Button5), Clamp(wheelX));
        return new GameInputPhysicalState(keys, pointer, controllers) { Pointers = pointers };
    }

    private static int Clamp(long value) => (int)Math.Clamp(value, int.MinValue, int.MaxValue);
}