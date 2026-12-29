using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Judge.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Judge.Functions;

internal static class JudgeInputFunctions
{
    private static readonly IEmulationModuleLocalization Localization = CoreHostFunctions.CreateLocalization(typeof(JudgeInputFunctions).Assembly, "RetroMediaLab.Emulation.Nintendo.Resources.Controllers");
    internal static string VisualId(int port) => port == JudgeConstants.OptionsGroup ? JudgeConstants.OptionsVisual : port == 0 ? JudgeConstants.ControlsVisual : JudgeConstants.SecondControlsVisual;
    internal static string TabName(int port)
    {
        var key = port == JudgeConstants.OptionsGroup ? "Options.Title" : port == 0 ? "Emulation.Nintendo.Common.Pad1" : "Emulation.Nintendo.Common.Pad2";
        return Localization.TryGetString(key, System.Globalization.CultureInfo.CurrentUICulture, out var value) ? value : key;
    }
    internal static IReadOnlyList<InputBindingDefinition> Definitions(int port) => port == JudgeConstants.OptionsGroup
        ? [new(JudgeConstants.Time, "Controllers.Time", "Keyboard:T"),
            new(JudgeConstants.GameB, "Controllers.GameB", "Keyboard:F2"),
            new(JudgeConstants.GameA, "Controllers.GameA", "Keyboard:F1"),
            new(JudgeConstants.Reset, "Common.Reset", "Keyboard:Return")]
        : [new(JudgeConstants.Hit, "Controllers.Hit", port == 0 ? "Keyboard:Up" : "Keyboard:W"),
            new(JudgeConstants.Dodge, "Controllers.Dodge", port == 0 ? "Keyboard:Down" : "Keyboard:S")];
    internal static MachineConfiguration Prepare(MachineConfiguration configuration)
    {
        var input = configuration.Input ?? new InputConfiguration(); var controllers = (input.Controllers ?? []).ToList();
        for (var port = 0; port < JudgeConstants.InputGroups; port++)
            if (!controllers.Any(binding => binding.Port == port))
                controllers.Add(new(port, PeripheralCategory.Joystick,
                    Mappings: Definitions(port).ToDictionary(definition => definition.Id, definition => definition.DefaultBinding),
                    VisualId: VisualId(port)));
        return configuration with { Input = input with { Controllers = controllers } };
    }
    internal static EmulationInputSnapshot Map(EmulationInputSnapshot snapshot, MachineConfiguration configuration)
    {
        var bindings = Prepare(configuration).Input!.Controllers!; var controllers = new EmulationControllerState[JudgeConstants.InputGroups];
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
