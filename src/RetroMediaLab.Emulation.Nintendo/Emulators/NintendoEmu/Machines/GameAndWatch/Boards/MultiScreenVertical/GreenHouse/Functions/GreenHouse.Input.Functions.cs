using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.GreenHouse.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.GreenHouse.Functions;

internal static class GreenHouseInputFunctions
{
    private static readonly IEmulationModuleLocalization Localization = CoreHostFunctions.CreateLocalization(typeof(GreenHouseInputFunctions).Assembly, "RetroMediaLab.Emulation.Nintendo.Resources.Controllers");
    internal static string VisualId(int port) => port == GreenHouseConstants.OptionsGroup ? GreenHouseConstants.OptionsVisual : GreenHouseConstants.ControlsVisual;
    internal static string TabName(int port)
    {
        var key = port == GreenHouseConstants.OptionsGroup ? "Options.Title" : "Emulation.Nintendo.Common.Pad1";
        return Localization.TryGetString(key, System.Globalization.CultureInfo.CurrentUICulture, out var value) ? value : key;
    }
    internal static IReadOnlyList<InputBindingDefinition> Definitions(int port) => port == GreenHouseConstants.OptionsGroup
        ? [new(GreenHouseConstants.Time, "Controllers.Time", "Keyboard:T"),
            new(GreenHouseConstants.GameB, "Controllers.GameB", "Keyboard:F2"),
            new(GreenHouseConstants.GameA, "Controllers.GameA", "Keyboard:F1"),
            new(GreenHouseConstants.Reset, "Common.Reset", "Keyboard:Return"),
            new(GreenHouseConstants.Alarm, "Controllers.Alarm", "Keyboard:F3")]
        : [new(GreenHouseConstants.Left, "Emulation.Controller.Action.Left", "Keyboard:Left"),
            new(GreenHouseConstants.Right, "Emulation.Controller.Action.Right", "Keyboard:Right"),
            new(GreenHouseConstants.Up, "Emulation.Controller.Action.Up", "Keyboard:Up"),
            new(GreenHouseConstants.Down, "Emulation.Controller.Action.Down", "Keyboard:Down"),
            new(GreenHouseConstants.Spray, "Controllers.Spray", "Keyboard:Space")];
    internal static MachineConfiguration Prepare(MachineConfiguration configuration)
    {
        var input = configuration.Input ?? new InputConfiguration(); var controllers = (input.Controllers ?? []).ToList();
        for (var port = 0; port < GreenHouseConstants.InputGroups; port++)
            if (!controllers.Any(binding => binding.Port == port))
                controllers.Add(new(port, PeripheralCategory.Joystick,
                    Mappings: Definitions(port).ToDictionary(definition => definition.Id, definition => definition.DefaultBinding),
                    VisualId: port == GreenHouseConstants.OptionsGroup ? GreenHouseConstants.OptionsVisual : GreenHouseConstants.ControlsVisual));
        return configuration with { Input = input with { Controllers = controllers } };
    }
    internal static EmulationInputSnapshot Map(EmulationInputSnapshot snapshot, MachineConfiguration configuration)
    {
        var bindings = Prepare(configuration).Input!.Controllers!; var controllers = new EmulationControllerState[GreenHouseConstants.InputGroups];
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
