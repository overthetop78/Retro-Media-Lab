using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Functions;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Constants;
using InputConstants = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Constants.ColorTvGame15InputConstants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Functions;

internal static class ColorTvGame15InputFunctions
{
    private static readonly EmulationControllerControls AnalogControls = new([new KeyValuePair<string, float>(InputConstants.AnalogAxis, 1f)]);
    internal static IReadOnlyList<InputBindingDefinition> Definitions(int port)
    {
        if (port != ColorTvGame15ConfigurationConstants.OptionsGroup) return [
            new(InputConstants.Up, InputSettingsFunctionsConstants.ResourceControllerActionLeft, port == 0 ? "Keyboard:W" : "Keyboard:Up")
                { OppositeDirectionId = InputConstants.Down, AxisMode = EmulationInputAxisMode.Analog },
            new(InputConstants.Down, InputSettingsFunctionsConstants.ResourceControllerActionRight, port == 0 ? "Keyboard:S" : "Keyboard:Down")
                { OppositeDirectionId = InputConstants.Up, AxisMode = EmulationInputAxisMode.Analog }
        ];
        return [
            Definition(InputConstants.Reset, "Reset", "Keyboard:Return"),
            Definition(InputConstants.NextGame, "NextGame", "Keyboard:F1"),
            Definition(InputConstants.Doubles, "Doubles", "Keyboard:F2"),
            Definition(InputConstants.SmallLeft, "SmallLeftPaddle", "Keyboard:F3"),
            Definition(InputConstants.SmallRight, "SmallRightPaddle", "Keyboard:F4"),
            Definition(InputConstants.FastBall, "FastBall", "Keyboard:F5"),
            Definition(InputConstants.Fire, "Fire", "Keyboard:Space")];
    }

    private static InputBindingDefinition Definition(string command, string resource, string binding) =>
        new(command, NintendoEmuResourceFunctions.ForMachine(ColorTvGame15ConfigurationConstants.ResourcePrefix, resource), binding);

    internal static MachineConfiguration Prepare(MachineConfiguration configuration)
    {
        var input = configuration.Input ?? new InputConfiguration();
        if (input.Controllers is { } existing
            && Enumerable.Range(0, ColorTvGame15ConfigurationConstants.InputGroupCount).All(port => existing.Any(binding => binding.Port == port)))
            return configuration;
        var controllers = (input.Controllers ?? []).ToList();
        for (var port = 0; port < ColorTvGame15ConfigurationConstants.InputGroupCount; port++)
        {
            if (controllers.Any(binding => binding.Port == port)) continue;
            controllers.Add(new(port, port == ColorTvGame15ConfigurationConstants.OptionsGroup ? PeripheralCategory.Joystick
                : configuration.Controllers?.ElementAtOrDefault(port) ?? PeripheralCategory.Joystick,
                Mappings: Definitions(port).ToDictionary(item => item.Id, item => item.DefaultBinding),
                VisualId: VisualId(port)));
        }
        return configuration with { Input = input with { Controllers = controllers } };
    }

    internal static EmulationInputSnapshot Map(EmulationInputSnapshot snapshot, MachineConfiguration configuration)
    {
        var bindings = Prepare(configuration).Input!.Controllers!;
        var controllers = new EmulationControllerState[ColorTvGame15ConfigurationConstants.InputGroupCount];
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
                if (port != ColorTvGame15ConfigurationConstants.OptionsGroup && binding.Mappings is { } mappings)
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
        ColorTvGame15ConfigurationConstants.OptionsGroup => ColorTvGame15ConfigurationConstants.OptionsVisualId,
        0 => ColorTvGame15ConfigurationConstants.VisualId,
        _ => ColorTvGame15ConfigurationConstants.RightVisualId
    };

    private static readonly IEmulationModuleLocalization Localization = CoreHostFunctions.CreateLocalization(
        typeof(ColorTvGame15InputFunctions).Assembly, "RetroMediaLab.Emulation.Nintendo.Resources.Emulation");

    internal static string TabName(int port)
    {
        var key = NintendoEmuResourceFunctions.ForMachine(ColorTvGame15ConfigurationConstants.ResourcePrefix, (port == ColorTvGame15ConfigurationConstants.OptionsGroup ? "Options" : port == 0 ? "Pad1" : "Pad2"));
        return Localization.TryGetString(key, System.Globalization.CultureInfo.CurrentUICulture, out var value) ? value : key;
    }
}
