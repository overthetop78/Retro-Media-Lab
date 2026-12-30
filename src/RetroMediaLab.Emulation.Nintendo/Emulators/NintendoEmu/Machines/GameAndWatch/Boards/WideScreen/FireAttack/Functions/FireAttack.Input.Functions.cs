using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.FireAttack.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.FireAttack.Functions;

internal static class FireAttackInputFunctions
{
    private static readonly IEmulationModuleLocalization Localization = CoreHostFunctions.CreateLocalization(typeof(FireAttackInputFunctions).Assembly, "RetroMediaLab.Emulation.Nintendo.Resources.Controllers");
    internal static string VisualId(int port) => port == FireAttackConstants.OptionsGroup ? FireAttackConstants.OptionsVisual : FireAttackConstants.ControlsVisual;
    internal static string TabName(int port)
    {
        var key = port == FireAttackConstants.OptionsGroup ? "Options.Title" : "Emulation.Nintendo.Common.Pad1";
        return Localization.TryGetString(key, System.Globalization.CultureInfo.CurrentUICulture, out var value) ? value : key;
    }
    internal static IReadOnlyList<InputBindingDefinition> Definitions(int port) => port == FireAttackConstants.OptionsGroup
        ? [new(FireAttackConstants.Time, "Controllers.Time", "Keyboard:T"),
            new(FireAttackConstants.GameB, "Controllers.GameB", "Keyboard:F2"),
            new(FireAttackConstants.GameA, "Controllers.GameA", "Keyboard:F1"),
            new(FireAttackConstants.Reset, "Common.Reset", "Keyboard:Return"),
            new(FireAttackConstants.Alarm, "Controllers.Alarm", "Keyboard:F3")]
        : [new("LeftUp", "Controllers.LeftUp", "Keyboard:Q"),
            new("RightUp", "Controllers.RightUp", "Keyboard:P"),
            new("LeftDown", "Controllers.LeftDown", "Keyboard:A"),
            new("RightDown", "Controllers.RightDown", "Keyboard:L")];
    internal static MachineConfiguration Prepare(MachineConfiguration configuration)
    {
        var input = configuration.Input ?? new InputConfiguration(); var controllers = (input.Controllers ?? []).ToList();
        for (var port = 0; port < FireAttackConstants.InputGroups; port++)
            if (!controllers.Any(binding => binding.Port == port))
                controllers.Add(new(port, PeripheralCategory.Joystick,
                    Mappings: Definitions(port).ToDictionary(definition => definition.Id, definition => definition.DefaultBinding),
                    VisualId: port == FireAttackConstants.OptionsGroup ? FireAttackConstants.OptionsVisual : FireAttackConstants.ControlsVisual));
        return configuration with { Input = input with { Controllers = controllers } };
    }
    internal static EmulationInputSnapshot Map(EmulationInputSnapshot snapshot, MachineConfiguration configuration)
    {
        var bindings = Prepare(configuration).Input!.Controllers!; var controllers = new EmulationControllerState[FireAttackConstants.InputGroups];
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
