using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.MickeyMouse.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.MickeyMouse.Functions;

internal static class MickeyMouseInputFunctions
{
    private static readonly IEmulationModuleLocalization Localization = CoreHostFunctions.CreateLocalization(typeof(MickeyMouseInputFunctions).Assembly, "RetroMediaLab.Emulation.Nintendo.Resources.Controllers");
    internal static string VisualId(int port) => port == MickeyMouseConstants.OptionsGroup ? MickeyMouseConstants.OptionsVisual : MickeyMouseConstants.ControlsVisual;
    internal static string TabName(int port)
    {
        var key = port == MickeyMouseConstants.OptionsGroup ? "Options.Title" : "Emulation.Nintendo.Common.Pad1";
        return Localization.TryGetString(key, System.Globalization.CultureInfo.CurrentUICulture, out var value) ? value : key;
    }
    internal static IReadOnlyList<InputBindingDefinition> Definitions(int port) => port == MickeyMouseConstants.OptionsGroup
        ? [new(MickeyMouseConstants.Time, "Controllers.Time", "Keyboard:T"),
            new(MickeyMouseConstants.GameB, "Controllers.GameB", "Keyboard:F2"),
            new(MickeyMouseConstants.GameA, "Controllers.GameA", "Keyboard:F1"),
            new(MickeyMouseConstants.Reset, "Common.Reset", "Keyboard:Return"),
            new(MickeyMouseConstants.Alarm, "Controllers.Alarm", "Keyboard:F3")]
        : [new("LeftUp", "Controllers.LeftUp", "Keyboard:Q"),
            new("RightUp", "Controllers.RightUp", "Keyboard:P"),
            new("LeftDown", "Controllers.LeftDown", "Keyboard:A"),
            new("RightDown", "Controllers.RightDown", "Keyboard:L")];
    internal static MachineConfiguration Prepare(MachineConfiguration configuration)
    {
        var input = configuration.Input ?? new InputConfiguration(); var controllers = (input.Controllers ?? []).ToList();
        for (var port = 0; port < MickeyMouseConstants.InputGroups; port++)
            if (!controllers.Any(binding => binding.Port == port))
                controllers.Add(new(port, PeripheralCategory.Joystick,
                    Mappings: Definitions(port).ToDictionary(definition => definition.Id, definition => definition.DefaultBinding),
                    VisualId: port == MickeyMouseConstants.OptionsGroup ? MickeyMouseConstants.OptionsVisual : MickeyMouseConstants.ControlsVisual));
        return configuration with { Input = input with { Controllers = controllers } };
    }
    internal static EmulationInputSnapshot Map(EmulationInputSnapshot snapshot, MachineConfiguration configuration)
    {
        var bindings = Prepare(configuration).Input!.Controllers!; var controllers = new EmulationControllerState[MickeyMouseConstants.InputGroups];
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
