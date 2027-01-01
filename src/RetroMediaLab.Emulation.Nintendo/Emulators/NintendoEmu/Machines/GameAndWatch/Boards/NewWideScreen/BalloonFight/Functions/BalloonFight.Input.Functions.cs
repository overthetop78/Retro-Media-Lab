using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.BalloonFight.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.BalloonFight.Functions;

internal static class BalloonFightInputFunctions
{
    private static readonly IEmulationModuleLocalization Localization = CoreHostFunctions.CreateLocalization(typeof(BalloonFightInputFunctions).Assembly, "RetroMediaLab.Emulation.Nintendo.Resources.Controllers");
    internal static string VisualId(int port) => port == BalloonFightConstants.OptionsGroup ? BalloonFightConstants.OptionsVisual : BalloonFightConstants.ControlsVisual;
    internal static string TabName(int port)
    {
        var key = port == BalloonFightConstants.OptionsGroup ? "Options.Title" : "Emulation.Nintendo.Common.Pad1";
        return Localization.TryGetString(key, System.Globalization.CultureInfo.CurrentUICulture, out var value) ? value : key;
    }
    internal static IReadOnlyList<InputBindingDefinition> Definitions(int port) => port == BalloonFightConstants.OptionsGroup
        ? [new(BalloonFightConstants.Time, "Controllers.Time", "Keyboard:T"),
            new(BalloonFightConstants.Game, "Emulation.Nintendo.Common.Game", "Keyboard:F1"),
            new(BalloonFightConstants.Reset, "Common.Reset", "Keyboard:Return"),
            new(BalloonFightConstants.Alarm, "Controllers.Alarm", "Keyboard:F3")]
        : [new(BalloonFightConstants.Left, "Emulation.Controller.Action.Left", "Keyboard:Left"),
            new(BalloonFightConstants.Right, "Emulation.Controller.Action.Right", "Keyboard:Right"),
            new(BalloonFightConstants.Up, "Emulation.Controller.Action.Up", "Keyboard:Up"),
            new(BalloonFightConstants.Down, "Emulation.Controller.Action.Down", "Keyboard:Down"),
            new(BalloonFightConstants.Eject, "Common.Eject", "Keyboard:Space")];

    internal static MachineConfiguration Prepare(MachineConfiguration configuration)
    {
        var input = configuration.Input ?? new InputConfiguration(); var controllers = (input.Controllers ?? []).ToList();
        for (var port = 0; port < BalloonFightConstants.InputGroups; port++)
            if (!controllers.Any(binding => binding.Port == port))
                controllers.Add(new(port, PeripheralCategory.Joystick,
                    Mappings: Definitions(port).ToDictionary(definition => definition.Id, definition => definition.DefaultBinding),
                    VisualId: port == BalloonFightConstants.OptionsGroup ? BalloonFightConstants.OptionsVisual : BalloonFightConstants.ControlsVisual));
        return configuration with { Input = input with { Controllers = controllers } };
    }
    internal static EmulationInputSnapshot Map(EmulationInputSnapshot snapshot, MachineConfiguration configuration)
    {
        var bindings = Prepare(configuration).Input!.Controllers!; var controllers = new EmulationControllerState[BalloonFightConstants.InputGroups];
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
