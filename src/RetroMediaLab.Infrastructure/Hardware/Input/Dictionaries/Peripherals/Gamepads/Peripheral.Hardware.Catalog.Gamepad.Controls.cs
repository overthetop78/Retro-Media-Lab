using RetroMediaLab.Infrastructure.Hardware.Input.Constants;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Infrastructure.Hardware.Input
    .Dictionaries.Peripherals;

public static partial class PeripheralHardwareCatalog
{
    private static IReadOnlyList<PeripheralControlDefinition>
        CreateStandardGamepadControls(
            bool supportsShare = false)
    {
        var controls =
            new List<PeripheralControlDefinition>
        {
            CreateButton(PeripheralControlIds.A, PeripheralGamepadControlConstants.A),
            CreateButton(PeripheralControlIds.B, PeripheralGamepadControlConstants.B),
            CreateButton(PeripheralControlIds.X, PeripheralGamepadControlConstants.X),
            CreateButton(PeripheralControlIds.Y, PeripheralGamepadControlConstants.Y),

            CreateButton(
                PeripheralControlIds.Menu,
                PeripheralGamepadControlConstants.Menu),

            CreateButton(
                PeripheralControlIds.Select,
                PeripheralGamepadControlConstants.View),

            CreateButton(
                PeripheralControlIds.Home,
                PeripheralGamepadControlConstants.Guide),

            CreateButton(
                PeripheralControlIds.LeftShoulder,
                PeripheralGamepadControlConstants.LB),

            CreateButton(
                PeripheralControlIds.RightShoulder,
                PeripheralGamepadControlConstants.RB),

            CreateButton(
                PeripheralControlIds.LeftStickClick,
                PeripheralGamepadControlConstants.LS),

            CreateButton(
                PeripheralControlIds.RightStickClick,
                PeripheralGamepadControlConstants.RS),

            CreateDirectionalPad(),

            CreateStickAxis(
                PeripheralControlIds.LeftStickX,
                PeripheralControlIds.LeftStick,
                PeripheralGamepadControlConstants.LeftStickX,
                PeripheralControlIds.Left,
                PeripheralControlIds.Right),

            CreateStickAxis(
                PeripheralControlIds.LeftStickY,
                PeripheralControlIds.LeftStick,
                PeripheralGamepadControlConstants.LeftStickY,
                PeripheralControlIds.Down,
                PeripheralControlIds.Up),

            CreateStickAxis(
                PeripheralControlIds.RightStickX,
                PeripheralControlIds.RightStick,
                PeripheralGamepadControlConstants.RightStickX,
                PeripheralControlIds.Left,
                PeripheralControlIds.Right),

            CreateStickAxis(
                PeripheralControlIds.RightStickY,
                PeripheralControlIds.RightStick,
                PeripheralGamepadControlConstants.RightStickY,
                PeripheralControlIds.Down,
                PeripheralControlIds.Up),

            CreateAnalogTrigger(
                PeripheralControlIds.LeftTrigger,
                PeripheralGamepadControlConstants.LT),

            CreateAnalogTrigger(
                PeripheralControlIds.RightTrigger,
                PeripheralGamepadControlConstants.RT)
        };

        if (supportsShare)
        {
            controls.Add(
                CreateButton(
                    PeripheralControlIds.Share,
                    PeripheralGamepadControlConstants.Share));
        }

        return controls.AsReadOnly();
    }

    private static IReadOnlyList<PeripheralControlDefinition> CreateSonyGamepadControls(bool dualSense)
    {
        var standard = CreateStandardGamepadControls();
        var controls = new List<PeripheralControlDefinition>(standard.Count);
        foreach (var control in standard)
        {
            string name = control.Id switch
            {
                PeripheralControlIds.A => PeripheralGamepadControlConstants.Cross,
                PeripheralControlIds.B => PeripheralGamepadControlConstants.Circle,
                PeripheralControlIds.X => PeripheralGamepadControlConstants.Square,
                PeripheralControlIds.Y => PeripheralGamepadControlConstants.Triangle,
                PeripheralControlIds.Menu => PeripheralGamepadControlConstants.Options,
                PeripheralControlIds.Select => dualSense ? PeripheralGamepadControlConstants.Create : PeripheralGamepadControlConstants.Share,
                PeripheralControlIds.Home => PeripheralGamepadControlConstants.PS,
                PeripheralControlIds.LeftShoulder => PeripheralGamepadControlConstants.L1,
                PeripheralControlIds.RightShoulder => PeripheralGamepadControlConstants.R1,
                PeripheralControlIds.LeftTrigger => PeripheralGamepadControlConstants.L2,
                PeripheralControlIds.RightTrigger => PeripheralGamepadControlConstants.R2,
                PeripheralControlIds.LeftStickClick => PeripheralGamepadControlConstants.L3,
                PeripheralControlIds.RightStickClick => PeripheralGamepadControlConstants.R3,
                _ => control.Name.Value
            };
            controls.Add(control with { Name = CreateControlName(name) });
        }
        controls.Add(new PeripheralControlDefinition(
            PeripheralControlIds.TouchPad, CreateControlName(PeripheralGamepadControlConstants.TouchPad), PeripheralControlKind.TouchSurface)
        {
            SupportsMultipleContacts = true,
            MaximumContacts = PeripheralGamepadControlConstants.TouchPadMaximumContacts
        });
        controls.Add(CreateButton(PeripheralControlIds.TouchPadClick, PeripheralGamepadControlConstants.TouchPadClick));
        if (dualSense)
            controls.Add(CreateButton(PeripheralControlIds.MicrophoneMute, PeripheralGamepadControlConstants.MicrophoneMute));
        return controls.AsReadOnly();
    }

    private static PeripheralControlDefinition
        CreateButton(
            string id,
            string name)
    {
        return new PeripheralControlDefinition(
            id,
            CreateControlName(name),
            PeripheralControlKind.Button);
    }

    private static PeripheralControlDefinition
        CreateDirectionalPad()
    {
        return new PeripheralControlDefinition(
            PeripheralControlIds.DirectionalPad,
            CreateControlName(PeripheralGamepadControlConstants.DirectionalPad),
            PeripheralControlKind.Switch)
        {
            Positions =
            [
                new(
                    PeripheralControlIds.Up,
                    CreateControlName(PeripheralGamepadControlConstants.Up)),

                new(
                    PeripheralControlIds.Down,
                    CreateControlName(PeripheralGamepadControlConstants.Down)),

                new(
                    PeripheralControlIds.Left,
                    CreateControlName(PeripheralGamepadControlConstants.Left)),

                new(
                    PeripheralControlIds.Right,
                    CreateControlName(PeripheralGamepadControlConstants.Right))
            ]
        };
    }

    private static PeripheralControlDefinition
        CreateStickAxis(
            string id,
            string groupId,
            string name,
            string negativeDirection,
            string positiveDirection)
    {
        return new PeripheralControlDefinition(
            id,
            CreateControlName(name),
            PeripheralControlKind.Axis)
        {
            AxisRange = PeripheralAxisRange.Bipolar,

            Minimum = -1d,

            Maximum = 1d,

            Neutral = 0d,

            GroupId = groupId,

            NegativeDirectionId = negativeDirection,

            PositiveDirectionId = positiveDirection
        };
    }

    private static PeripheralControlDefinition
        CreateAnalogTrigger(
            string id,
            string name)
    {
        return new PeripheralControlDefinition(
            id,
            CreateControlName(name),
            PeripheralControlKind.Axis)
        {
            AxisRange = PeripheralAxisRange.Unipolar,

            Minimum = 0d,

            Maximum = 1d,

            Neutral = 0d
        };
    }
    private static PeripheralName CreateControlName(string value)
        => new(value, !(value.StartsWith(PeripheralGamepadControlConstants.ResourcePrefix, StringComparison.Ordinal)
            || value.StartsWith(PeripheralGamepadControlConstants.ControllerResourcePrefix, StringComparison.Ordinal)
            || value.StartsWith(PeripheralGamepadControlConstants.EmulationResourcePrefix, StringComparison.Ordinal)));
}
