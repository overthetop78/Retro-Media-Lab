using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Infrastructure.Hardware.Input.Constants;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;

public static partial class PeripheralHardwareCatalog
{
    private static void RegisterNintendoGamepads(Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        RegisterColorTvGame6Controls(definitions);
        RegisterColorTvGame15Controls(definitions);
        RegisterRacing112Controls(definitions);
        RegisterComputerTvGameControls(definitions);
        RegisterBlockKuzushiControls(definitions);
        RegisterGameWatchBallControls(definitions);
        definitions.Add(PeripheralHardwareIds.Nintendo64Pad,
            new PeripheralHardwareDefinition(PeripheralHardwareIds.Nintendo64Pad,
                PeripheralGamepadIdentificationConstants.Nintendo64Name,
                PeripheralGamepadIdentificationConstants.NintendoManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                AssociatedMachines = [new(PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralGamepadIdentificationConstants.Nintendo64Machine)],
                Controls = CreateNintendo64Controls()
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameCubePad,
            new PeripheralHardwareDefinition(PeripheralHardwareIds.NintendoGameCubePad,
                PeripheralGamepadIdentificationConstants.GameCubeName,
                PeripheralGamepadIdentificationConstants.NintendoManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                AssociatedMachines = [new(PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralGamepadIdentificationConstants.GameCubeMachine)],
                Controls = CreateGameCubeControls()
            });
        definitions.Add(PeripheralHardwareIds.NintendoGameCubeWaveBird,
            new PeripheralHardwareDefinition(PeripheralHardwareIds.NintendoGameCubeWaveBird,
                PeripheralGamepadIdentificationConstants.WaveBirdName,
                PeripheralGamepadIdentificationConstants.NintendoManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                AssociatedMachines = [new(PeripheralGamepadIdentificationConstants.NintendoManufacturer, PeripheralGamepadIdentificationConstants.GameCubeMachine)],
                Controls = CreateGameCubeControls()
            });
    }

    private static IReadOnlyList<PeripheralControlDefinition>
        CreateGameCubeControls()
    {
        return
        [
            CreateDirectionalPad(),

            CreateButton(PeripheralControlIds.A, PeripheralGamepadControlConstants.A),
            CreateButton(PeripheralControlIds.B, PeripheralGamepadControlConstants.B),
            CreateButton(PeripheralControlIds.X, PeripheralGamepadControlConstants.X),
            CreateButton(PeripheralControlIds.Y, PeripheralGamepadControlConstants.Y),
            CreateButton(PeripheralControlIds.Z, PeripheralGamepadControlConstants.Z),

            CreateButton(
                PeripheralControlIds.Start,
                PeripheralGamepadControlConstants.StartPause),

            CreateStickAxis(
                PeripheralControlIds.LeftStickX,
                PeripheralControlIds.LeftStick,
                PeripheralGamepadControlConstants.ControlStickX,
                PeripheralControlIds.Left,
                PeripheralControlIds.Right),

            CreateStickAxis(
                PeripheralControlIds.LeftStickY,
                PeripheralControlIds.LeftStick,
                PeripheralGamepadControlConstants.ControlStickY,
                PeripheralControlIds.Down,
                PeripheralControlIds.Up),

            CreateStickAxis(
                PeripheralControlIds.RightStickX,
                PeripheralControlIds.RightStick,
                PeripheralGamepadControlConstants.CStickX,
                PeripheralControlIds.Left,
                PeripheralControlIds.Right),

            CreateStickAxis(
                PeripheralControlIds.RightStickY,
                PeripheralControlIds.RightStick,
                PeripheralGamepadControlConstants.CStickY,
                PeripheralControlIds.Down,
                PeripheralControlIds.Up),

            CreateAnalogTrigger(
                PeripheralControlIds.LeftTrigger,
                PeripheralGamepadControlConstants.L),

            CreateAnalogTrigger(
                PeripheralControlIds.RightTrigger,
                PeripheralGamepadControlConstants.R),

            CreateButton(
                PeripheralControlIds.LeftTriggerClick,
                PeripheralGamepadControlConstants.LeftTriggerClickName),

            CreateButton(
                PeripheralControlIds.RightTriggerClick,
                PeripheralGamepadControlConstants.RightTriggerClickName)
        ];
    }

    private static IReadOnlyList<PeripheralControlDefinition> CreateNintendo64Controls()
    {
        return
        [
            CreateDirectionalPad(),
            CreateButton(PeripheralControlIds.A, PeripheralGamepadControlConstants.A),
            CreateButton(PeripheralControlIds.B, PeripheralGamepadControlConstants.B),
            CreateButton(PeripheralControlIds.Z, PeripheralGamepadControlConstants.Z),
            CreateButton(PeripheralControlIds.Start, PeripheralGamepadControlConstants.StartUpper),
            CreateButton(PeripheralControlIds.LeftShoulder, PeripheralGamepadControlConstants.L),
            CreateButton(PeripheralControlIds.RightShoulder, PeripheralGamepadControlConstants.R),
            CreateButton(PeripheralControlIds.CUp, PeripheralGamepadControlConstants.CUp),
            CreateButton(PeripheralControlIds.CDown, PeripheralGamepadControlConstants.CDown),
            CreateButton(PeripheralControlIds.CLeft, PeripheralGamepadControlConstants.CLeft),
            CreateButton(PeripheralControlIds.CRight, PeripheralGamepadControlConstants.CRight),
            CreateStickAxis(PeripheralControlIds.LeftStickX, PeripheralControlIds.LeftStick,
                PeripheralGamepadControlConstants.ControlStickX, PeripheralControlIds.Left, PeripheralControlIds.Right),
            CreateStickAxis(PeripheralControlIds.LeftStickY, PeripheralControlIds.LeftStick,
                PeripheralGamepadControlConstants.ControlStickY, PeripheralControlIds.Down, PeripheralControlIds.Up)
        ];
    }
}
