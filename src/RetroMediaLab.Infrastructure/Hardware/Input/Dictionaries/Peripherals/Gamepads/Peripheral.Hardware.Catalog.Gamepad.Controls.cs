using static RetroMediaLab.Emulation.Functions.PeripheralControlDefinitionFunctions;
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
            CreateButton(PeripheralControlIds.A, PeripheralControlNames.A),
            CreateButton(PeripheralControlIds.B, PeripheralControlNames.B),
            CreateButton(PeripheralControlIds.X, PeripheralControlNames.X),
            CreateButton(PeripheralControlIds.Y, PeripheralControlNames.Y),

            CreateButton(
                PeripheralControlIds.Menu,
                PeripheralControlNames.Menu),

            CreateButton(
                PeripheralControlIds.Select,
                PeripheralControlNames.View),

            CreateButton(
                PeripheralControlIds.Home,
                PeripheralControlNames.Guide),

            CreateButton(
                PeripheralControlIds.LeftShoulder,
                PeripheralControlNames.LB),

            CreateButton(
                PeripheralControlIds.RightShoulder,
                PeripheralControlNames.RB),

            CreateButton(
                PeripheralControlIds.LeftStickClick,
                PeripheralControlNames.LS),

            CreateButton(
                PeripheralControlIds.RightStickClick,
                PeripheralControlNames.RS),

            CreateDirectionalPad(),

            CreateStickAxis(
                PeripheralControlIds.LeftStickX,
                PeripheralControlIds.LeftStick,
                PeripheralControlNames.LeftStickX,
                PeripheralControlIds.Left,
                PeripheralControlIds.Right),

            CreateStickAxis(
                PeripheralControlIds.LeftStickY,
                PeripheralControlIds.LeftStick,
                PeripheralControlNames.LeftStickY,
                PeripheralControlIds.Down,
                PeripheralControlIds.Up),

            CreateStickAxis(
                PeripheralControlIds.RightStickX,
                PeripheralControlIds.RightStick,
                PeripheralControlNames.RightStickX,
                PeripheralControlIds.Left,
                PeripheralControlIds.Right),

            CreateStickAxis(
                PeripheralControlIds.RightStickY,
                PeripheralControlIds.RightStick,
                PeripheralControlNames.RightStickY,
                PeripheralControlIds.Down,
                PeripheralControlIds.Up),

            CreateAnalogTrigger(
                PeripheralControlIds.LeftTrigger,
                PeripheralControlNames.LT),

            CreateAnalogTrigger(
                PeripheralControlIds.RightTrigger,
                PeripheralControlNames.RT)
        };

        if (supportsShare)
        {
            controls.Add(
                CreateButton(
                    PeripheralControlIds.Share,
                    PeripheralControlNames.Share));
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
                PeripheralControlIds.A => PeripheralControlNames.Cross,
                PeripheralControlIds.B => PeripheralControlNames.Circle,
                PeripheralControlIds.X => PeripheralControlNames.Square,
                PeripheralControlIds.Y => PeripheralControlNames.Triangle,
                PeripheralControlIds.Menu => PeripheralControlNames.Options,
                PeripheralControlIds.Select => dualSense ? PeripheralControlNames.Create : PeripheralControlNames.Share,
                PeripheralControlIds.Home => PeripheralControlNames.PS,
                PeripheralControlIds.LeftShoulder => PeripheralControlNames.L1,
                PeripheralControlIds.RightShoulder => PeripheralControlNames.R1,
                PeripheralControlIds.LeftTrigger => PeripheralControlNames.L2,
                PeripheralControlIds.RightTrigger => PeripheralControlNames.R2,
                PeripheralControlIds.LeftStickClick => PeripheralControlNames.L3,
                PeripheralControlIds.RightStickClick => PeripheralControlNames.R3,
                _ => control.Name.Value
            };
            controls.Add(control with { Name = CreateControlName(name) });
        }
        controls.Add(new PeripheralControlDefinition(
            PeripheralControlIds.TouchPad, CreateControlName(PeripheralControlNames.TouchPad), PeripheralControlKind.TouchSurface)
        {
            SupportsMultipleContacts = true,
            MaximumContacts = PeripheralControlNames.TouchPadMaximumContacts
        });
        controls.Add(CreateButton(PeripheralControlIds.TouchPadClick, PeripheralControlNames.TouchPadClick));
        if (dualSense)
            controls.Add(CreateButton(PeripheralControlIds.MicrophoneMute, PeripheralControlNames.MicrophoneMute));
        return controls.AsReadOnly();
    }

}
