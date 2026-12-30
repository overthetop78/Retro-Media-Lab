using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Safebuster.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Safebuster.Functions;

internal static class SafebusterInputFunctions
{
    private static readonly IEmulationModuleLocalization Localization = CoreHostFunctions.CreateLocalization(typeof(SafebusterInputFunctions).Assembly, "RetroMediaLab.Emulation.Nintendo.Resources.Controllers");
    internal static string VisualId(int port) => port == SafebusterConstants.OptionsGroup ? SafebusterConstants.OptionsVisual : SafebusterConstants.ControlsVisual;
    internal static string TabName(int port)
    {
        var key = port == SafebusterConstants.OptionsGroup ? "Options.Title" : "Emulation.Nintendo.Common.Pad1";
        return Localization.TryGetString(key, System.Globalization.CultureInfo.CurrentUICulture, out var value) ? value : key;
    }
    internal static IReadOnlyList<InputBindingDefinition> Definitions(int port) => port == SafebusterConstants.OptionsGroup
        ? [new(SafebusterConstants.Time, "Controllers.Time", "Keyboard:T"),
            new(SafebusterConstants.GameB, "Controllers.GameB", "Keyboard:F2"),
            new(SafebusterConstants.GameA, "Controllers.GameA", "Keyboard:F1"),
            new(SafebusterConstants.Reset, "Common.Reset", "Keyboard:Return"),
            new(SafebusterConstants.Alarm, "Controllers.Alarm", "Keyboard:F3")]
        : [new(SafebusterConstants.Left, "Emulation.Controller.Action.Left", "Keyboard:Left"),
            new(SafebusterConstants.Right, "Emulation.Controller.Action.Right", "Keyboard:Right")];
    internal static MachineConfiguration Prepare(MachineConfiguration configuration)
    {
        var input = configuration.Input ?? new InputConfiguration(); var controllers = (input.Controllers ?? []).ToList();
        for (var port = 0; port < SafebusterConstants.InputGroups; port++)
            if (!controllers.Any(binding => binding.Port == port))
                controllers.Add(new(port, PeripheralCategory.Joystick,
                    Mappings: Definitions(port).ToDictionary(definition => definition.Id, definition => definition.DefaultBinding),
                    VisualId: port == SafebusterConstants.OptionsGroup ? SafebusterConstants.OptionsVisual : SafebusterConstants.ControlsVisual));
        return configuration with { Input = input with { Controllers = controllers } };
    }
    internal static EmulationInputSnapshot Map(EmulationInputSnapshot snapshot, MachineConfiguration configuration)
    {
        var bindings = Prepare(configuration).Input!.Controllers!; var controllers = new EmulationControllerState[SafebusterConstants.InputGroups];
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
