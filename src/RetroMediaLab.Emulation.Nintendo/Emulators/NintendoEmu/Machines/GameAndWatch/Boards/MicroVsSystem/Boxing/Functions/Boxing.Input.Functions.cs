using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MicroVsSystem.Boxing.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MicroVsSystem.Boxing.Functions;

internal static class BoxingInputFunctions
{
    private static readonly IEmulationModuleLocalization Localization = CoreHostFunctions.CreateLocalization(typeof(BoxingInputFunctions).Assembly, "RetroMediaLab.Emulation.Nintendo.Resources.Controllers");
    internal static string VisualId(int port) => port == BoxingConstants.OptionsGroup ? BoxingConstants.OptionsVisual : port == 1 ? BoxingConstants.Player2Visual : BoxingConstants.ControlsVisual;
    internal static string TabName(int port)
    {
        var key = port == BoxingConstants.OptionsGroup ? "Options.Title" : port == 1 ? "Emulation.Nintendo.Common.Pad2" : "Emulation.Nintendo.Common.Pad1";
        return Localization.TryGetString(key, System.Globalization.CultureInfo.CurrentUICulture, out var value) ? value : key;
    }
    internal static IReadOnlyList<InputBindingDefinition> Definitions(int port) => port == BoxingConstants.OptionsGroup
        ? [new(BoxingConstants.Time, "Controllers.Time", "Keyboard:T"),
            new(BoxingConstants.GameA, "Controllers.GameA", "Keyboard:F1"),
            new(BoxingConstants.GameB, "Controllers.GameB", "Keyboard:F2"),
            new(BoxingConstants.Reset, "Common.Reset", "Keyboard:Return"),
            new(BoxingConstants.Alarm, "Controllers.Alarm", "Keyboard:F3")]
        : [new(BoxingConstants.Up, "Emulation.Controller.Action.Up", port == 1 ? "Keyboard:W" : "Keyboard:Up"),
            new(BoxingConstants.Down, "Emulation.Controller.Action.Down", port == 1 ? "Keyboard:S" : "Keyboard:Down"),
            new(BoxingConstants.Left, "Emulation.Controller.Action.Left", port == 1 ? "Keyboard:A" : "Keyboard:Left"),
            new(BoxingConstants.Right, "Emulation.Controller.Action.Right", port == 1 ? "Keyboard:D" : "Keyboard:Right"),
            new(BoxingConstants.Hit, "Controllers.Hit", port == 1 ? "Keyboard:Q" : "Keyboard:Space")];

    internal static MachineConfiguration Prepare(MachineConfiguration configuration)
    {
        var input = configuration.Input ?? new InputConfiguration(); var controllers = (input.Controllers ?? []).ToList();
        for (var port = 0; port < BoxingConstants.InputGroups; port++)
            if (!controllers.Any(binding => binding.Port == port))
                controllers.Add(new(port, PeripheralCategory.Joystick,
                    Mappings: Definitions(port).ToDictionary(definition => definition.Id, definition => definition.DefaultBinding),
                    VisualId: VisualId(port)));
        return configuration with { Input = input with { Controllers = controllers } };
    }
    internal static EmulationInputSnapshot Map(EmulationInputSnapshot snapshot, MachineConfiguration configuration)
    {
        var bindings = Prepare(configuration).Input!.Controllers!; var controllers = new EmulationControllerState[BoxingConstants.InputGroups];
        for (var port = 0; port < controllers.Length; port++)
        {
            var binding = bindings.First(item => item.Port == port); uint buttons = 0;
            if (binding.Peripheral != PeripheralCategory.None)
            {
                var source = EmulationSdk.InputProcessing.ResolveController(binding.DeviceId, snapshot.Controllers, port);
                var definitions = Definitions(port);
                for (var index = 0; index < definitions.Count; index++)
                    if (binding.Mappings?.TryGetValue(definitions[index].Id, out var expression) == true
                        && EmulationSdk.InputProcessing.InputSourcePressure(expression, source, snapshot) > .5f) buttons |= 1u << index;
            }
            controllers[port] = EmulationControllerState.Empty with { Buttons = buttons };
        }
        return snapshot with { Controllers = controllers };
    }
}
