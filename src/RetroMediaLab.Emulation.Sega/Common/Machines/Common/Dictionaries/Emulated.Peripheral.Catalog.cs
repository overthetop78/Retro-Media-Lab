using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Constants;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using System.Collections.Frozen;
using static RetroMediaLab.Emulation.Functions.PeripheralControlDefinitionFunctions;
namespace RetroMediaLab.Emulation.Sega.Common.Machines.Common.Dictionaries;
/// <summary>Descriptions des commandes émulées Sega ; aucune identification de périphérique hôte.</summary>
internal static class EmulatedPeripheralCatalog
{
    internal static IReadOnlyDictionary<string, PeripheralHardwareDefinition> All { get; } = Create();
    private static IReadOnlyDictionary<string, PeripheralHardwareDefinition> Create()
    {
        var definitions = new Dictionary<string, PeripheralHardwareDefinition>(StringComparer.Ordinal);
        RegisterSegaGamepads(definitions);
        return definitions.ToFrozenDictionary(StringComparer.Ordinal);
    }

    private static void RegisterSegaGamepads(
        Dictionary<string, PeripheralHardwareDefinition> definitions)
    {
        definitions.Add(
            PeripheralHardwareIds.Dreamcast,
            new PeripheralHardwareDefinition(
                PeripheralHardwareIds.Dreamcast,
                EmulatedPeripheralConstants.DreamcastName,
                EmulatedPeripheralConstants.SegaManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                AssociatedMachines =
                [
                    new(EmulatedPeripheralConstants.SegaManufacturer, EmulatedPeripheralConstants.DreamcastMachine)
                ],

                Controls = CreateDreamcastControls()
            });

        definitions.Add(
            PeripheralHardwareIds.Saturn,
            new PeripheralHardwareDefinition(
                PeripheralHardwareIds.Saturn,
                EmulatedPeripheralConstants.SaturnName,
                EmulatedPeripheralConstants.SegaManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                AssociatedMachines =
                [
                    new(EmulatedPeripheralConstants.SegaManufacturer, EmulatedPeripheralConstants.SaturnMachine)
                ],

                Controls = CreateSaturnControls(
                    analog: false)
            });

        definitions.Add(
            PeripheralHardwareIds.Saturn3D,
            new PeripheralHardwareDefinition(
                PeripheralHardwareIds.Saturn3D,
                EmulatedPeripheralConstants.Saturn3DName,
                EmulatedPeripheralConstants.SegaManufacturer,
                PeripheralHardwareCategory.Gamepad)
            {
                AssociatedMachines =
                [
                    new(EmulatedPeripheralConstants.SegaManufacturer, EmulatedPeripheralConstants.SaturnMachine)
                ],

                Controls = CreateSaturnControls(
                    analog: true)
            });
    }

    private static IReadOnlyList<PeripheralControlDefinition>
        CreateDreamcastControls()
    {
        return
        [
            CreateDirectionalPad(),

            CreateButton(PeripheralControlIds.A, PeripheralControlNames.A),
            CreateButton(PeripheralControlIds.B, PeripheralControlNames.B),
            CreateButton(PeripheralControlIds.X, PeripheralControlNames.X),
            CreateButton(PeripheralControlIds.Y, PeripheralControlNames.Y),

            CreateButton(
                PeripheralControlIds.Start,
                PeripheralControlNames.Start),

            CreateStickAxis(
                PeripheralControlIds.LeftStickX,
                PeripheralControlIds.LeftStick,
                PeripheralControlNames.AnalogStickX,
                PeripheralControlIds.Left,
                PeripheralControlIds.Right),

            CreateStickAxis(
                PeripheralControlIds.LeftStickY,
                PeripheralControlIds.LeftStick,
                PeripheralControlNames.AnalogStickY,
                PeripheralControlIds.Down,
                PeripheralControlIds.Up),

            CreateAnalogTrigger(
                PeripheralControlIds.LeftTrigger,
                PeripheralControlNames.L),

            CreateAnalogTrigger(
                PeripheralControlIds.RightTrigger,
                PeripheralControlNames.R)
        ];
    }

    private static IReadOnlyList<PeripheralControlDefinition>
        CreateSaturnControls(bool analog)
    {
        var controls =
            new List<PeripheralControlDefinition>
        {
            CreateDirectionalPad(),

            CreateButton(PeripheralControlIds.A, PeripheralControlNames.A),
            CreateButton(PeripheralControlIds.B, PeripheralControlNames.B),
            CreateButton(PeripheralControlIds.C, PeripheralControlNames.C),

            CreateButton(PeripheralControlIds.X, PeripheralControlNames.X),
            CreateButton(PeripheralControlIds.Y, PeripheralControlNames.Y),
            CreateButton(PeripheralControlIds.Z, PeripheralControlNames.Z),

            CreateButton(
                PeripheralControlIds.Start,
                PeripheralControlNames.Start)
        };

        if (analog)
        {
            controls.AddRange(
            [
                CreateStickAxis(
                    PeripheralControlIds.LeftStickX,
                    PeripheralControlIds.LeftStick,
                    PeripheralControlNames.AnalogStickX,
                    PeripheralControlIds.Left,
                    PeripheralControlIds.Right),

                CreateStickAxis(
                    PeripheralControlIds.LeftStickY,
                    PeripheralControlIds.LeftStick,
                    PeripheralControlNames.AnalogStickY,
                    PeripheralControlIds.Down,
                    PeripheralControlIds.Up),

                CreateAnalogTrigger(
                    PeripheralControlIds.LeftTrigger,
                    PeripheralControlNames.L),

                CreateAnalogTrigger(
                    PeripheralControlIds.RightTrigger,
                    PeripheralControlNames.R)
            ]);
        }
        else
        {
            controls.AddRange(
            [
                CreateButton(
                    PeripheralControlIds.LeftTrigger,
                    PeripheralControlNames.L),

                CreateButton(
                    PeripheralControlIds.RightTrigger,
                    PeripheralControlNames.R)
            ]);
        }

        return controls.AsReadOnly();
    }
}
