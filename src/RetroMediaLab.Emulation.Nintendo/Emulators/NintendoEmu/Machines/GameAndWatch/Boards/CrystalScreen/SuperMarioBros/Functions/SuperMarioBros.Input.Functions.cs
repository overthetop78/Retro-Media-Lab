using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.CrystalScreen.SuperMarioBros.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.CrystalScreen.SuperMarioBros.Functions;

internal static class SuperMarioBrosInputFunctions
{
    private static readonly IEmulationModuleLocalization Localization = CoreHostFunctions.CreateLocalization(typeof(SuperMarioBrosInputFunctions).Assembly, "RetroMediaLab.Emulation.Nintendo.Resources.Controllers");
    internal static string VisualId(int port) => port == SuperMarioBrosConstants.OptionsGroup ? SuperMarioBrosConstants.OptionsVisual : SuperMarioBrosConstants.ControlsVisual;
    internal static string TabName(int port)
    {
        var key = port == SuperMarioBrosConstants.OptionsGroup ? "Options.Title" : "Emulation.Nintendo.Common.Pad1";
        return Localization.TryGetString(key, System.Globalization.CultureInfo.CurrentUICulture, out var value) ? value : key;
    }
    internal static IReadOnlyList<InputBindingDefinition> Definitions(int port) => port == SuperMarioBrosConstants.OptionsGroup
        ? [new(SuperMarioBrosConstants.Time, "Controllers.Time", "Keyboard:T"),
            new(SuperMarioBrosConstants.Game, "Emulation.Nintendo.Common.Game", "Keyboard:F1"),
            new(SuperMarioBrosConstants.Reset, "Common.Reset", "Keyboard:Return"),
            new(SuperMarioBrosConstants.Alarm, "Controllers.Alarm", "Keyboard:F3")]
        : [new(SuperMarioBrosConstants.Left, "Emulation.Controller.Action.Left", "Keyboard:Left"),
            new(SuperMarioBrosConstants.Right, "Emulation.Controller.Action.Right", "Keyboard:Right"),
            new(SuperMarioBrosConstants.Up, "Emulation.Controller.Action.Up", "Keyboard:Up"),
            new(SuperMarioBrosConstants.Down, "Emulation.Controller.Action.Down", "Keyboard:Down"),
            new(SuperMarioBrosConstants.Jump, "Controllers.Jump", "Keyboard:Space")];

    internal static MachineConfiguration Prepare(MachineConfiguration configuration)
    {
        var input = configuration.Input ?? new InputConfiguration(); var controllers = (input.Controllers ?? []).ToList();
        for (var port = 0; port < SuperMarioBrosConstants.InputGroups; port++)
            if (!controllers.Any(binding => binding.Port == port))
                controllers.Add(new(port, PeripheralCategory.Joystick,
                    Mappings: Definitions(port).ToDictionary(definition => definition.Id, definition => definition.DefaultBinding),
                    VisualId: port == SuperMarioBrosConstants.OptionsGroup ? SuperMarioBrosConstants.OptionsVisual : SuperMarioBrosConstants.ControlsVisual));
        return configuration with { Input = input with { Controllers = controllers } };
    }
    internal static EmulationInputSnapshot Map(EmulationInputSnapshot snapshot, MachineConfiguration configuration)
    {
        var bindings = Prepare(configuration).Input!.Controllers!; var controllers = new EmulationControllerState[SuperMarioBrosConstants.InputGroups];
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
