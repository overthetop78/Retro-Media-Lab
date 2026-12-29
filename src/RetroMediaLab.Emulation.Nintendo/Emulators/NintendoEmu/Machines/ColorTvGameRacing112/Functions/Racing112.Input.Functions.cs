using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Functions;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Constants;
using InputConstants = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Constants.Racing112InputConstants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Functions;

internal static class Racing112InputFunctions
{
    private static readonly EmulationControllerControls AnalogControls = new([new KeyValuePair<string, float>(InputConstants.AnalogAxis, 1f)]);
    internal static IReadOnlyList<InputBindingDefinition> Definitions(int port)
    {
        if (port != Racing112ConfigurationConstants.OptionsGroup)
        {
            var definitions = new List<InputBindingDefinition>
            {
                new(InputConstants.Up, InputSettingsFunctionsConstants.ResourceControllerActionLeft, port == 0 ? "Keyboard:W" : "Keyboard:Up")
                    { OppositeDirectionId = InputConstants.Down, AxisMode = EmulationInputAxisMode.Analog },
                new(InputConstants.Down, InputSettingsFunctionsConstants.ResourceControllerActionRight, port == 0 ? "Keyboard:S" : "Keyboard:Down")
                    { OppositeDirectionId = InputConstants.Up, AxisMode = EmulationInputAxisMode.Analog }
            };
            if (port == 0) definitions.Add(Definition(InputConstants.Gear, "Gear", "Keyboard:Space"));
            return definitions;
        }
        return [
            Definition(InputConstants.Reset, "Start", "Keyboard:Return"),
            Definition(InputConstants.NextCourse, "Course", "Keyboard:F1"),
            Definition(InputConstants.NextSpeed, "Speed", "Keyboard:F2"),
            Definition(InputConstants.Zigzag, "Zigzag", "Keyboard:F3"),
            Definition(InputConstants.GuardRail, "GuardRail", "Keyboard:F4"),
            Definition(InputConstants.BadRoad, "BadRoad", "Keyboard:F5"),
            Definition(InputConstants.Traffic, "Traffic", "Keyboard:F6")];
    }

    private static InputBindingDefinition Definition(string command, string resource, string binding) =>
        new(command, NintendoEmuResourceFunctions.ForMachine(Racing112ConfigurationConstants.ResourcePrefix, resource), binding);

    internal static MachineConfiguration Prepare(MachineConfiguration configuration)
    {
        var input = configuration.Input ?? new InputConfiguration();
        if (input.Controllers is { } existing
            && Enumerable.Range(0, Racing112ConfigurationConstants.InputGroupCount).All(port => existing.Any(binding => binding.Port == port)))
            return configuration;
        var controllers = (input.Controllers ?? []).ToList();
        for (var port = 0; port < Racing112ConfigurationConstants.InputGroupCount; port++)
        {
            if (controllers.Any(binding => binding.Port == port)) continue;
            controllers.Add(new(port, port == Racing112ConfigurationConstants.OptionsGroup ? PeripheralCategory.Joystick
                : configuration.Controllers?.ElementAtOrDefault(port) ?? PeripheralCategory.Joystick,
                Mappings: Definitions(port).ToDictionary(item => item.Id, item => item.DefaultBinding),
                VisualId: VisualId(port)));
        }
        return configuration with { Input = input with { Controllers = controllers } };
    }

    internal static EmulationInputSnapshot Map(EmulationInputSnapshot snapshot, MachineConfiguration configuration)
    {
        var bindings = Prepare(configuration).Input!.Controllers!;
        var controllers = new EmulationControllerState[Racing112ConfigurationConstants.InputGroupCount];
        for (var port = 0; port < controllers.Length; port++)
        {
            var binding = bindings.First(item => item.Port == port);
            uint buttons = 0;
            short axis = 0;
            var analog = false;
            if (binding.Peripheral != PeripheralCategory.None)
            {
                var source = EmulationSdk.InputProcessing.ResolveController(binding.DeviceId, snapshot.Controllers, port);
                foreach (var mapping in binding.Mappings ?? new Dictionary<string, string>())
                    if (InputConstants.Buttons.TryGetValue(mapping.Key, out var index) && !string.IsNullOrWhiteSpace(mapping.Value)
                        && EmulationSdk.InputProcessing.InputSourcePressure(mapping.Value, source, snapshot) > .5f)
                        buttons |= 1u << index;
                if (port != Racing112ConfigurationConstants.OptionsGroup && binding.Mappings is { } mappings)
                {
                    bool AnalogSource(string command) => mappings.TryGetValue(command, out var expression)
                        && expression.StartsWith(InputSnapshotFunctionsConstants.Controller, StringComparison.OrdinalIgnoreCase)
                        && EmulationSdk.InputProcessing.OppositeControllerAxisSource(expression) is not null;
                    analog = AnalogSource(InputConstants.Up) || AnalogSource(InputConstants.Down);
                    if (analog) axis = EmulationSdk.InputProcessing.MapControllerAxis(mappings, InputConstants.Down, InputConstants.Up,
                        source, snapshot.Controllers, snapshot.Keys, EmulationSdk.InputProcessing.PhysicalMouse(snapshot), binding.DeadZonePercent);
                }
            }
            controllers[port] = EmulationControllerState.Empty with { Buttons = buttons, LeftY = axis,
                Controls = analog ? AnalogControls : EmulationControllerControls.Empty };
        }
        return snapshot with { Controllers = controllers };
    }

    internal static string VisualId(int port) => port switch
    {
        Racing112ConfigurationConstants.OptionsGroup => Racing112ConfigurationConstants.OptionsVisualId,
        0 => Racing112ConfigurationConstants.VisualId,
        _ => Racing112ConfigurationConstants.RightVisualId
    };

    private static readonly IEmulationModuleLocalization Localization = CoreHostFunctions.CreateLocalization(
        typeof(Racing112InputFunctions).Assembly, "RetroMediaLab.Emulation.Nintendo.Resources.Emulation");

    internal static string TabName(int port)
    {
        var key = NintendoEmuResourceFunctions.ForMachine(Racing112ConfigurationConstants.ResourcePrefix, (port == Racing112ConfigurationConstants.OptionsGroup ? "Options" : port == 0 ? "Pad1" : "Pad2"));
        return Localization.TryGetString(key, System.Globalization.CultureInfo.CurrentUICulture, out var value) ? value : key;
    }
}
