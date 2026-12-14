using RetroMediaLab.App.Services.Input.Emulation.Windows;
using System.Runtime.InteropServices;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using RetroMediaLab.Tests.Application.TestInfrastructure;
using RetroMediaLab.Tests.Interface.DeviceSettingsViews;

namespace RetroMediaLab.Tests.Interface;

[Collection("WPF")]
public sealed class GameInputPhysicalStateTests
{
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(false, true, true)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    public void DetailedReaderUsesDirectStateOrExistingMapperOnlyWhenAvailable(bool direct, bool hasMapper, bool hasArrays)
    {
        int mapperCalls = 0;
        var mapper = ControlledDependencies.Simulate<IGameInputMapper>((method, args) =>
        {
            mapperCalls++;
            if (method.Name == "GetGamepadAxisMappingInfo")
            {
                args[1] = new GameInputAxisMapping { ControllerElementKind = GameInputElementKind.Axis, ControllerIndex = 0 };
                return (GameInputGamepadAxes)args[0]! == GameInputGamepadAxes.LeftThumbstickX;
            }
            if (method.Name == "GetGamepadButtonMappingInfo")
            {
                args[1] = new GameInputButtonMapping { ControllerElementKind = GameInputElementKind.Button, ControllerIndex = 2 };
                return (GameInputGamepadButtons)args[0]! == GameInputGamepadButtons.A;
            }
            throw new InvalidOperationException(method.Name);
        });
        var directState = new GameInputGamepadState { LeftThumbstickX = .9f, Buttons = GameInputGamepadButtons.B };
        var reading = Reading(direct ? directState : null);
        var descriptor = DeviceListScenarios.Device("detailed");
        var entry = new GameInputDeviceEntry(descriptor.Id, descriptor.ProductName,
            GameInputKind.Gamepad | (hasArrays ? GameInputKind.Controller : 0), null!, IntPtr.Zero, hasMapper ? mapper : null, true, descriptor);
        var released = new List<object>();
        var previous = GameInputDiagnostics.LastDetailedRead;
        try
        {
            var result = GameInputControllerStateReader.ReadDetailed(Input(reading), entry, new Dictionary<string, byte[]>(),
                new Dictionary<string, GameInputSystemButtons>(), _ => false,
                value => { if (value is not null) released.Add(value); });
            if (direct)
            {
                Assert.Equal(directState, result.Gamepad);
                Assert.Equal(0, mapperCalls);
            }
            else if (hasMapper && hasArrays)
            {
                Assert.True(mapperCalls > 0);
                Assert.True(result.Gamepad.HasValue);
                Assert.Equal(-.5f, result.Gamepad.Value.LeftThumbstickX);
                Assert.Equal(GameInputGamepadButtons.A, result.Gamepad.Value.Buttons);
            }
            else
            {
                Assert.Null(result.Gamepad);
                Assert.Equal(0, mapperCalls);
            }
            Assert.Same(reading, Assert.Single(released));
        }
        finally { GameInputDiagnostics.LastDetailedRead = previous; }
    }

    [Fact]
    public void NativeArraysPreserveButtonsAxesAndSwitches()
    {
        var state = GameInputControllerStateReader.ReadControllerArrays(Reading());
        Assert.Equal(new byte[] { 1, 0, 1 }, state.Buttons);
        Assert.Equal(new float[] { .25f, .8f }, state.Axes);
        Assert.Equal(new[] { 3 }, state.Switches);
    }

    [Fact]
    public void NativeGamepadMapperPreservesMappedKindsInversionAndDirections()
    {
        var mapper = ControlledDependencies.Simulate<IGameInputMapper>((method, args) =>
        {
            if (method.Name == "GetGamepadAxisMappingInfo")
            {
                var axis = (GameInputGamepadAxes)args[0]!;
                var mapping = axis switch
                {
                    GameInputGamepadAxes.LeftTrigger => new GameInputAxisMapping { ControllerElementKind = GameInputElementKind.Axis, ControllerIndex = 0 },
                    GameInputGamepadAxes.RightTrigger => new GameInputAxisMapping { ControllerElementKind = GameInputElementKind.Button, ControllerIndex = 2 },
                    GameInputGamepadAxes.LeftThumbstickX => new GameInputAxisMapping { ControllerElementKind = GameInputElementKind.Axis, ControllerIndex = 1 },
                    GameInputGamepadAxes.LeftThumbstickY => new GameInputAxisMapping { ControllerElementKind = GameInputElementKind.Axis, ControllerIndex = 0, IsInverted = true },
                    GameInputGamepadAxes.RightThumbstickX => new GameInputAxisMapping { ControllerElementKind = GameInputElementKind.Switch, ControllerIndex = 0, ReferenceDirection = GameInputSwitchPosition.Right },
                    _ => default
                };
                args[1] = mapping;
                return axis != GameInputGamepadAxes.RightThumbstickY;
            }
            if (method.Name == "GetGamepadButtonMappingInfo")
            {
                var button = (GameInputGamepadButtons)args[0]!;
                args[1] = button switch
                {
                    GameInputGamepadButtons.A => new GameInputButtonMapping { ControllerElementKind = GameInputElementKind.Button, ControllerIndex = 2 },
                    GameInputGamepadButtons.B => new GameInputButtonMapping { ControllerElementKind = GameInputElementKind.Axis, ControllerIndex = 0, IsInverted = true },
                    GameInputGamepadButtons.DPadRight => new GameInputButtonMapping { ControllerElementKind = GameInputElementKind.Switch, ControllerIndex = 0, SwitchPosition = GameInputSwitchPosition.Right },
                    _ => default(GameInputButtonMapping)
                };
                return button is GameInputGamepadButtons.A or GameInputGamepadButtons.B or GameInputGamepadButtons.DPadRight;
            }
            throw new InvalidOperationException(method.Name);
        });
        var mapped = GameInputGamepadStateMapper.Map(mapper, [.25f, .8f], [1, 0, 1], [3]);
        Assert.Equal(.25f, mapped.LeftTrigger);
        Assert.Equal(1f, mapped.RightTrigger);
        Assert.Equal(.6f, mapped.LeftThumbstickX, 6);
        Assert.Equal(.5f, mapped.LeftThumbstickY);
        Assert.Equal(1f, mapped.RightThumbstickX);
        Assert.Equal(0f, mapped.RightThumbstickY);
        Assert.Equal(GameInputGamepadButtons.A | GameInputGamepadButtons.B | GameInputGamepadButtons.DPadRight, mapped.Buttons);
    }

    [Fact]
    public void DetailedReaderPreservesValuesAndReleasesReading()
    {
        var reading = Reading();
        var input = ControlledDependencies.Simulate<IGameInput>((method, args) =>
        {
            if (method.Name != "GetCurrentReading") throw new InvalidOperationException(method.Name);
            args[2] = reading;
            return 0;
        });
        var descriptor = DeviceListScenarios.Device("physical");
        var entry = new GameInputDeviceEntry(descriptor.Id, descriptor.ProductName, GameInputKind.Controller, null!, IntPtr.Zero, null, true, descriptor);
        var released = new List<object>();
        var previous = GameInputDiagnostics.LastDetailedRead;
        try
        {
            var state = GameInputControllerStateReader.ReadDetailed(input, entry, new Dictionary<string, byte[]>(),
                new Dictionary<string, GameInputSystemButtons> { [descriptor.Id] = GameInputSystemButtons.Guide }, _ => false,
                value => { if (value is not null) released.Add(value); });
            Assert.Equal(descriptor.Id, state.DeviceId);
            Assert.Equal(17UL, state.Timestamp);
            Assert.Equal(GameInputSystemButtons.Guide, state.SystemButtons);
            Assert.Equal(new float[] { .25f, .8f }, state.Controls.Where(control => control.Type == GameInputControlType.Axis).Select(control => control.Value));
            Assert.Equal(new float[] { 1, 0, 1 }, state.Controls.Where(control => control.Type == GameInputControlType.Button).Select(control => control.Value));
            Assert.Equal(GameInputSwitchPosition.Right, Assert.Single(state.Controls, control => control.Type == GameInputControlType.Switch).SwitchPosition);
            Assert.Same(reading, Assert.Single(released));
        }
        finally
        {
            GameInputDiagnostics.LastDetailedRead = previous;
        }
    }

    private static IGameInputReading Reading(GameInputGamepadState? gamepad = null) => ControlledDependencies.Simulate<IGameInputReading>((method, args) =>
    {
        switch (method.Name)
        {
            case "GetInputKind": return gamepad.HasValue ? GameInputKind.Controller | GameInputKind.Gamepad : GameInputKind.Controller;
            case "GetControllerButtonCount": return 3u;
            case "GetControllerAxisCount": return 2u;
            case "GetControllerSwitchCount": return 1u;
            case "GetControllerButtonState": Marshal.Copy(new byte[] { 1, 0, 1 }, 0, (IntPtr)args[1]!, 3); return 3u;
            case "GetControllerAxisState": Marshal.Copy(new float[] { .25f, .8f }, 0, (IntPtr)args[1]!, 2); return 2u;
            case "GetControllerSwitchState": Marshal.Copy(new[] { 3 }, 0, (IntPtr)args[1]!, 1); return 1u;
            case "GetRawReport": args[0] = null; return false;
            case "GetGamepadState": args[0] = gamepad.GetValueOrDefault(); return gamepad.HasValue;
            case "GetTimestamp": return 17UL;
            default: throw new InvalidOperationException(method.Name);
        }
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PhysicalReadThenEmulationMappingPreservesQuantizedValues(bool hasGamepad)
    {
        var gamepad = new GameInputGamepadState
        {
            Buttons = GameInputGamepadButtons.A | GameInputGamepadButtons.DPadUp,
            LeftThumbstickX = .5f, LeftThumbstickY = -.25f,
            RightThumbstickX = -1f, RightThumbstickY = 1f,
            LeftTrigger = .25f
        };
        var reading = Reading(hasGamepad ? gamepad : null);
        var input = Input(reading);
        var descriptor = DeviceListScenarios.Device("quantized");
        var entry = new GameInputDeviceEntry(descriptor.Id, descriptor.ProductName,
            GameInputKind.Controller | (hasGamepad ? GameInputKind.Gamepad : 0), null!, IntPtr.Zero, null, true, descriptor);
        var released = new List<object>();
        var previous = GameInputDiagnostics.LastRead;
        try
        {
            var physical = GameInputControllerStateReader.Read(input, entry,
                new Dictionary<string, GameInputSystemButtons> { [descriptor.Id] = GameInputSystemButtons.Guide | GameInputSystemButtons.Share },
                _ => false, value => { if (value is not null) released.Add(value); });
            var result = GameInputEmulationStateMapper.Map(physical);
            Assert.Equal(descriptor.Id, result.DeviceId);
            Assert.Equal(1f, result.Controls["Button0"]);
            Assert.Equal(0f, result.Controls["Button1"]);
            Assert.Equal(.25f, result.Controls["Axis0"]);
            Assert.Equal(.8f, result.Controls["Axis1"]);
            Assert.Equal(3f, result.Controls["Switch0"]);
            Assert.Same(reading, Assert.Single(released));
            if (hasGamepad)
            {
                Assert.Equal((1u << 8) | (1u << 4) | (1u << 12) | (1u << 16) | (1u << 17), result.Buttons);
                Assert.Equal(16384, result.LeftX);
                Assert.Equal(8192, result.LeftY);
                Assert.Equal(-32767, result.RightX);
                Assert.Equal(-32767, result.RightY);
                Assert.Equal(8192, result.LeftTrigger);
                Assert.Equal(0, result.RightTrigger);
            }
            else
            {
                Assert.Equal(0u, result.Buttons);
                Assert.Equal(0, result.LeftX);
                Assert.Equal(0, result.LeftTrigger);
            }
        }
        finally { GameInputDiagnostics.LastRead = previous; }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void KeyboardReaderReturnsRawKeysAndReleasesOnFailure(bool fail)
    {
        var reading = ControlledDependencies.Simulate<IGameInputReading>((method, args) =>
        {
            if (fail) throw new InvalidOperationException();
            if (method.Name == "GetKeyCount") return 2u;
            if (method.Name != "GetKeyState") throw new InvalidOperationException(method.Name);
            var pointer = (IntPtr)args[1]!;
            Marshal.StructureToPtr(new GameInputKeyState { ScanCode = 30, VirtualKey = 65, CodePoint = 97 }, pointer, false);
            Marshal.StructureToPtr(new GameInputKeyState { ScanCode = 48, VirtualKey = 66, CodePoint = 98 },
                pointer + Marshal.SizeOf<GameInputKeyState>(), false);
            return 2u;
        });
        var released = new List<object>();
        var keys = GameInputKeyboardStateReader.Read(Input(reading), Entry(GameInputKind.Keyboard),
            exception => exception is InvalidOperationException, value => { if (value is not null) released.Add(value); });
        Assert.Same(reading, Assert.Single(released));
        if (fail) Assert.Empty(keys);
        else
        {
            Assert.Equal(new byte[] { 65, 66 }, keys.Select(key => key.VirtualKey));
            Assert.Equal(new uint[] { 30, 48 }, keys.Select(key => key.ScanCode));
            Assert.Equal(new uint[] { 97, 98 }, keys.Select(key => key.CodePoint));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MouseReaderReturnsRawPositionAndReleasesOnFailure(bool fail)
    {
        var reading = ControlledDependencies.Simulate<IGameInputReading>((method, args) =>
        {
            if (fail) throw new InvalidOperationException();
            if (method.Name != "GetMouseState") throw new InvalidOperationException(method.Name);
            args[0] = new GameInputMouseState { PositionX = 12, PositionY = -7, WheelX = 3, WheelY = 120, Buttons = GameInputMouseButtons.Left };
            return true;
        });
        var released = new List<object>();
        var success = GameInputMouseStateReader.TryRead(Input(reading), Entry(GameInputKind.Mouse), out var state,
            exception => exception is InvalidOperationException, value => { if (value is not null) released.Add(value); });
        Assert.Equal(!fail, success);
        Assert.Same(reading, Assert.Single(released));
        if (!fail)
        {
            Assert.Equal(12, state.PositionX);
            Assert.Equal(-7, state.PositionY);
            Assert.Equal(3, state.WheelX);
            Assert.Equal(120, state.WheelY);
            Assert.Equal(GameInputMouseButtons.Left, state.Buttons);
        }
    }

    private static IGameInput Input(IGameInputReading reading) =>
        ControlledDependencies.Simulate<IGameInput>((method, args) =>
        {
            if (method.Name != "GetCurrentReading") throw new InvalidOperationException(method.Name);
            args[2] = reading;
            return 0;
        });

    private static GameInputDeviceEntry Entry(GameInputKind kind)
    {
        var descriptor = DeviceListScenarios.Device("native");
        return new(descriptor.Id, descriptor.ProductName, kind, null!, IntPtr.Zero, null, false, descriptor);
    }
}
