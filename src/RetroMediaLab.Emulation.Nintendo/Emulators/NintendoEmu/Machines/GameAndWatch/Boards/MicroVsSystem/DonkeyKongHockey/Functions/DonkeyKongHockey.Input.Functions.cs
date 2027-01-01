using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MicroVsSystem.DonkeyKongHockey.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MicroVsSystem.DonkeyKongHockey.Functions;

internal static class DonkeyKongHockeyInputFunctions
{
    private static readonly IEmulationModuleLocalization Localization = CoreHostFunctions.CreateLocalization(typeof(DonkeyKongHockeyInputFunctions).Assembly, "RetroMediaLab.Emulation.Nintendo.Resources.Controllers");
    internal static string VisualId(int port) => port == DonkeyKongHockeyConstants.OptionsGroup ? DonkeyKongHockeyConstants.OptionsVisual : port == 1 ? DonkeyKongHockeyConstants.Player2Visual : DonkeyKongHockeyConstants.ControlsVisual;
    internal static string TabName(int port)
    {
        var key = port == DonkeyKongHockeyConstants.OptionsGroup ? "Options.Title" : port == 1 ? "Emulation.Nintendo.Common.Pad2" : "Emulation.Nintendo.Common.Pad1";
        return Localization.TryGetString(key, System.Globalization.CultureInfo.CurrentUICulture, out var value) ? value : key;
    }
    internal static IReadOnlyList<InputBindingDefinition> Definitions(int port) => port == DonkeyKongHockeyConstants.OptionsGroup
        ? [new(DonkeyKongHockeyConstants.Time, "Controllers.Time", "Keyboard:T"),
            new(DonkeyKongHockeyConstants.GameA, "Controllers.GameA", "Keyboard:F1"),
            new(DonkeyKongHockeyConstants.GameB, "Controllers.GameB", "Keyboard:F2"),
            new(DonkeyKongHockeyConstants.Reset, "Common.Reset", "Keyboard:Return"),
            new(DonkeyKongHockeyConstants.Alarm, "Controllers.Alarm", "Keyboard:F3")]
        : [new(DonkeyKongHockeyConstants.Up, "Emulation.Controller.Action.Up", port == 1 ? "Keyboard:W" : "Keyboard:Up"),
            new(DonkeyKongHockeyConstants.Down, "Emulation.Controller.Action.Down", port == 1 ? "Keyboard:S" : "Keyboard:Down"),
            new(DonkeyKongHockeyConstants.Left, "Emulation.Controller.Action.Left", port == 1 ? "Keyboard:A" : "Keyboard:Left"),
            new(DonkeyKongHockeyConstants.Right, "Emulation.Controller.Action.Right", port == 1 ? "Keyboard:D" : "Keyboard:Right"),
            new(DonkeyKongHockeyConstants.Hit, "Controllers.Hit", port == 1 ? "Keyboard:Q" : "Keyboard:Space")];

    internal static MachineConfiguration Prepare(MachineConfiguration configuration)
    {
        var input = configuration.Input ?? new InputConfiguration(); var controllers = (input.Controllers ?? []).ToList();
        for (var port = 0; port < DonkeyKongHockeyConstants.InputGroups; port++)
            if (!controllers.Any(binding => binding.Port == port))
                controllers.Add(new(port, PeripheralCategory.Joystick,
                    Mappings: Definitions(port).ToDictionary(definition => definition.Id, definition => definition.DefaultBinding),
                    VisualId: VisualId(port)));
        return configuration with { Input = input with { Controllers = controllers } };
    }
    internal static EmulationInputSnapshot Map(EmulationInputSnapshot snapshot, MachineConfiguration configuration)
    {
        var bindings = Prepare(configuration).Input!.Controllers!; var controllers = new EmulationControllerState[DonkeyKongHockeyConstants.InputGroups];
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
