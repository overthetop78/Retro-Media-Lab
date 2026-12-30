using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.MariosCementFactory.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.MariosCementFactory.Functions;

internal static class MariosCementFactoryInputFunctions
{
    private static readonly IEmulationModuleLocalization Localization = CoreHostFunctions.CreateLocalization(typeof(MariosCementFactoryInputFunctions).Assembly, "RetroMediaLab.Emulation.Nintendo.Resources.Controllers");
    internal static string VisualId(int port) => port == MariosCementFactoryConstants.OptionsGroup ? MariosCementFactoryConstants.OptionsVisual : MariosCementFactoryConstants.ControlsVisual;
    internal static string TabName(int port)
    {
        var key = port == MariosCementFactoryConstants.OptionsGroup ? "Options.Title" : "Emulation.Nintendo.Common.Pad1";
        return Localization.TryGetString(key, System.Globalization.CultureInfo.CurrentUICulture, out var value) ? value : key;
    }
    internal static IReadOnlyList<InputBindingDefinition> Definitions(int port) => port == MariosCementFactoryConstants.OptionsGroup
        ? [new(MariosCementFactoryConstants.Time, "Controllers.Time", "Keyboard:T"),
            new(MariosCementFactoryConstants.GameA, "Controllers.GameA", "Keyboard:F1"),
            new(MariosCementFactoryConstants.GameB, "Controllers.GameB", "Keyboard:F2"),
            new(MariosCementFactoryConstants.Reset, "Common.Reset", "Keyboard:Return"),
            new(MariosCementFactoryConstants.Alarm, "Controllers.Alarm", "Keyboard:F3")]
        : [new(MariosCementFactoryConstants.Left, "Emulation.Controller.Action.Left", "Keyboard:Left"),
            new(MariosCementFactoryConstants.Right, "Emulation.Controller.Action.Right", "Keyboard:Right"),
            new(MariosCementFactoryConstants.Open, "Controllers.Open", "Keyboard:Space")];

    internal static MachineConfiguration Prepare(MachineConfiguration configuration)
    {
        var input = configuration.Input ?? new InputConfiguration(); var controllers = (input.Controllers ?? []).ToList();
        for (var port = 0; port < MariosCementFactoryConstants.InputGroups; port++)
            if (!controllers.Any(binding => binding.Port == port))
                controllers.Add(new(port, PeripheralCategory.Joystick,
                    Mappings: Definitions(port).ToDictionary(definition => definition.Id, definition => definition.DefaultBinding),
                    VisualId: port == MariosCementFactoryConstants.OptionsGroup ? MariosCementFactoryConstants.OptionsVisual : MariosCementFactoryConstants.ControlsVisual));
        return configuration with { Input = input with { Controllers = controllers } };
    }
    internal static EmulationInputSnapshot Map(EmulationInputSnapshot snapshot, MachineConfiguration configuration)
    {
        var bindings = Prepare(configuration).Input!.Controllers!; var controllers = new EmulationControllerState[MariosCementFactoryConstants.InputGroups];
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
