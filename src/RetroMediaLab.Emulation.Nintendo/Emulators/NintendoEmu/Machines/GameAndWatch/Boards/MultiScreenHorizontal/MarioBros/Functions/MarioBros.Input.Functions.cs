using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenHorizontal.MarioBros.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenHorizontal.MarioBros.Functions;

internal static class MarioBrosInputFunctions
{
    private static readonly IEmulationModuleLocalization Localization = CoreHostFunctions.CreateLocalization(typeof(MarioBrosInputFunctions).Assembly, "RetroMediaLab.Emulation.Nintendo.Resources.Controllers");
    internal static string VisualId(int port) => port == MarioBrosConstants.OptionsGroup ? MarioBrosConstants.OptionsVisual : MarioBrosConstants.ControlsVisual;
    internal static string TabName(int port)
    {
        var key = port == MarioBrosConstants.OptionsGroup ? "Options.Title" : "Emulation.Nintendo.Common.Pad1";
        return Localization.TryGetString(key, System.Globalization.CultureInfo.CurrentUICulture, out var value) ? value : key;
    }
    internal static IReadOnlyList<InputBindingDefinition> Definitions(int port) => port == MarioBrosConstants.OptionsGroup
        ? [new(MarioBrosConstants.Time, "Controllers.Time", "Keyboard:T"),
            new(MarioBrosConstants.GameA, "Controllers.GameA", "Keyboard:F1"),
            new(MarioBrosConstants.GameB, "Controllers.GameB", "Keyboard:F2"),
            new(MarioBrosConstants.Reset, "Common.Reset", "Keyboard:Return"),
            new(MarioBrosConstants.Alarm, "Controllers.Alarm", "Keyboard:F3")]
        : [new(MarioBrosConstants.LeftUp, "Controllers.Luigi.Up", "Keyboard:W"),
            new(MarioBrosConstants.LeftDown, "Controllers.Luigi.Down", "Keyboard:S"),
            new(MarioBrosConstants.RightUp, "Controllers.Mario.Up", "Keyboard:Up"),
            new(MarioBrosConstants.RightDown, "Controllers.Mario.Down", "Keyboard:Down")];
    internal static MachineConfiguration Prepare(MachineConfiguration configuration)
    {
        var input = configuration.Input ?? new InputConfiguration(); var controllers = (input.Controllers ?? []).ToList();
        for (var port = 0; port < MarioBrosConstants.InputGroups; port++)
            if (!controllers.Any(binding => binding.Port == port))
                controllers.Add(new(port, PeripheralCategory.Joystick,
                    Mappings: Definitions(port).ToDictionary(definition => definition.Id, definition => definition.DefaultBinding),
                    VisualId: port == MarioBrosConstants.OptionsGroup ? MarioBrosConstants.OptionsVisual : MarioBrosConstants.ControlsVisual));
        return configuration with { Input = input with { Controllers = controllers } };
    }
    internal static EmulationInputSnapshot Map(EmulationInputSnapshot snapshot, MachineConfiguration configuration)
    {
        var bindings = Prepare(configuration).Input!.Controllers!; var controllers = new EmulationControllerState[MarioBrosConstants.InputGroups];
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
