using RetroMediaLab.App.Contracts.Input.Emulation;
using RetroMediaLab.App.Functions.Input.Keyboard;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using RetroMediaLab.Emulation;
using System.Windows.Input;

namespace RetroMediaLab.App.Services.Input.Emulation.Windows;

internal static class WindowsEmulationInputMapper
{
    internal static EmulationHostInputState Map(
        WindowsPhysicalInputState state,
        IReadOnlyList<EmulationControllerState> controllers)
    {
        var keys = new HashSet<EmulationKey>();

        foreach (var keyState in state.Keys)
        {
            if (EmulationKeyMapper.TryMap(
                    KeyInterop.KeyFromVirtualKey(
                        keyState.VirtualKey),
                    out var key))
            {
                keys.Add(key);
            }
        }

        long deltaX = 0;
        long deltaY = 0;
        long wheelX = 0;
        long wheelY = 0;

        var mouseButtons = GameInputMouseButtons.None;
        var pointers = new List<EmulationPointerState>();

        foreach (var mouse in state.Mice)
        {
            pointers.Add(
                CreatePointer(
                    mouse.DeltaX,
                    mouse.DeltaY,
                    mouse.WheelX,
                    mouse.WheelY,
                    mouse.Buttons)
                with
                {
                    DeviceId = mouse.DeviceId
                });

            deltaX += mouse.DeltaX;
            deltaY += mouse.DeltaY;
            wheelX += mouse.WheelX;
            wheelY += mouse.WheelY;
            mouseButtons |= mouse.Buttons;
        }

        var pointer = CreatePointer(
            deltaX,
            deltaY,
            wheelX,
            wheelY,
            mouseButtons);

        return new EmulationHostInputState(
            keys,
            pointer,
            controllers)
        {
            Pointers = pointers
        };
    }

    private static EmulationPointerState CreatePointer(
        long deltaX,
        long deltaY,
        long wheelX,
        long wheelY,
        GameInputMouseButtons buttons)
        => new(
            Clamp(deltaX),
            Clamp(deltaY),
            Clamp(wheelY),

            buttons.HasFlag(GameInputMouseButtons.Left),
            buttons.HasFlag(GameInputMouseButtons.Right),
            buttons.HasFlag(GameInputMouseButtons.Middle),
            buttons.HasFlag(GameInputMouseButtons.Button4),
            buttons.HasFlag(GameInputMouseButtons.Button5),

            Clamp(wheelX));

    private static int Clamp(long value)
        => (int)Math.Clamp(
            value,
            int.MinValue,
            int.MaxValue);
}
