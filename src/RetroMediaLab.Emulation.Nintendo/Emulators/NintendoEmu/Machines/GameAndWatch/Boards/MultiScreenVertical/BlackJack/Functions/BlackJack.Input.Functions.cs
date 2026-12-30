using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BlackJack.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BlackJack.Functions;

internal static class BlackJackInputFunctions
{
    private static readonly IEmulationModuleLocalization Localization = CoreHostFunctions.CreateLocalization(typeof(BlackJackInputFunctions).Assembly, "RetroMediaLab.Emulation.Nintendo.Resources.Controllers");
    internal static string VisualId(int port) => port == BlackJackConstants.OptionsGroup ? BlackJackConstants.OptionsVisual : BlackJackConstants.ControlsVisual;
    internal static string TabName(int port)
    {
        var key = port == BlackJackConstants.OptionsGroup ? "Options.Title" : "Emulation.Nintendo.Common.Pad1";
        return Localization.TryGetString(key, System.Globalization.CultureInfo.CurrentUICulture, out var value) ? value : key;
    }
    internal static IReadOnlyList<InputBindingDefinition> Definitions(int port) => port == BlackJackConstants.OptionsGroup
        ? [new(BlackJackConstants.Time, "Controllers.Time", "Keyboard:T"),
            new(BlackJackConstants.GameB, "Controllers.GameB", "Keyboard:F2"),
            new(BlackJackConstants.GameA, "Controllers.GameA", "Keyboard:F1"),
            new(BlackJackConstants.Reset, "Common.Reset", "Keyboard:F12"),
            new(BlackJackConstants.Alarm, "Controllers.Alarm", "Keyboard:F3")]
        : [new(BlackJackConstants.DoubleDown, "Controllers.DoubleDown", "Keyboard:Q"),
            new(BlackJackConstants.Hit, "Controllers.BetHit", "Keyboard:A"),
            new(BlackJackConstants.Stand, "Controllers.BetStand", "Keyboard:L"),
            new(BlackJackConstants.Enter, "Controllers.Enter", "Keyboard:Return")];
    internal static MachineConfiguration Prepare(MachineConfiguration configuration)
    {
        var input = configuration.Input ?? new InputConfiguration(); var controllers = (input.Controllers ?? []).ToList();
        for (var port = 0; port < BlackJackConstants.InputGroups; port++)
            if (!controllers.Any(binding => binding.Port == port))
                controllers.Add(new(port, PeripheralCategory.Joystick,
                    Mappings: Definitions(port).ToDictionary(definition => definition.Id, definition => definition.DefaultBinding),
                    VisualId: port == BlackJackConstants.OptionsGroup ? BlackJackConstants.OptionsVisual : BlackJackConstants.ControlsVisual));
        return configuration with { Input = input with { Controllers = controllers } };
    }
    internal static EmulationInputSnapshot Map(EmulationInputSnapshot snapshot, MachineConfiguration configuration)
    {
        var bindings = Prepare(configuration).Input!.Controllers!; var controllers = new EmulationControllerState[BlackJackConstants.InputGroups];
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
