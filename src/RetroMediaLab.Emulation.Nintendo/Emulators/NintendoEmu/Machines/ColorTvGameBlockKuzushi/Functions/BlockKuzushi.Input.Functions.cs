using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Functions;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Constants;
using InputConstants = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Constants.BlockKuzushiInputConstants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Functions;

internal static class BlockKuzushiInputFunctions
{
    private static readonly EmulationControllerControls AnalogControls = new([new KeyValuePair<string, float>(InputConstants.AnalogAxis, 1f)]);
    internal static IReadOnlyList<InputBindingDefinition> Definitions(int port) => port == BlockKuzushiConfigurationConstants.OptionsGroup
        ? [Definition(InputConstants.Reset, "Reset", "Keyboard:Return"),
           Definition(InputConstants.NextGame, "Game", "Keyboard:F1"),
           Definition(InputConstants.NextBalls, "Balls", "Keyboard:F2")]
        : [new(InputConstants.Up, InputSettingsFunctionsConstants.ResourceControllerActionLeft, "Keyboard:Left")
               { OppositeDirectionId = InputConstants.Down, AxisMode = EmulationInputAxisMode.Analog },
           new(InputConstants.Down, InputSettingsFunctionsConstants.ResourceControllerActionRight, "Keyboard:Right")
               { OppositeDirectionId = InputConstants.Up, AxisMode = EmulationInputAxisMode.Analog },
           Definition(InputConstants.Serve, "Serve", "Keyboard:Space")];

    private static InputBindingDefinition Definition(string command, string resource, string binding) =>
        new(command, NintendoEmuResourceFunctions.ForMachine(BlockKuzushiConfigurationConstants.ResourcePrefix, resource), binding);

    internal static MachineConfiguration Prepare(MachineConfiguration configuration)
    {
        var input = configuration.Input ?? new InputConfiguration();
        if (input.Controllers is { } existing
            && Enumerable.Range(0, BlockKuzushiConfigurationConstants.InputGroupCount).All(port => existing.Any(binding => binding.Port == port)))
            return configuration;
        var controllers = (input.Controllers ?? []).ToList();
        for (var port = 0; port < BlockKuzushiConfigurationConstants.InputGroupCount; port++)
        {
            if (controllers.Any(binding => binding.Port == port)) continue;
            controllers.Add(new(port, port == BlockKuzushiConfigurationConstants.OptionsGroup ? PeripheralCategory.Joystick
                : configuration.Controllers?.ElementAtOrDefault(port) ?? PeripheralCategory.Joystick,
                Mappings: Definitions(port).ToDictionary(item => item.Id, item => item.DefaultBinding),
                VisualId: VisualId(port)));
        }
        return configuration with { Input = input with { Controllers = controllers } };
    }

    internal static EmulationInputSnapshot Map(EmulationInputSnapshot snapshot, MachineConfiguration configuration)
    {
        var bindings = Prepare(configuration).Input!.Controllers!;
        var controllers = new EmulationControllerState[BlockKuzushiConfigurationConstants.InputGroupCount];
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
                if (port != BlockKuzushiConfigurationConstants.OptionsGroup && binding.Mappings is { } mappings)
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
        BlockKuzushiConfigurationConstants.OptionsGroup => BlockKuzushiConfigurationConstants.OptionsVisualId,
        0 => BlockKuzushiConfigurationConstants.VisualId,
        _ => BlockKuzushiConfigurationConstants.VisualId
    };

    private static readonly IEmulationModuleLocalization Localization = CoreHostFunctions.CreateLocalization(
        typeof(BlockKuzushiInputFunctions).Assembly, "RetroMediaLab.Emulation.Nintendo.Resources.Emulation");

    internal static string TabName(int port)
    {
        var key = NintendoEmuResourceFunctions.ForMachine(BlockKuzushiConfigurationConstants.ResourcePrefix, (port == BlockKuzushiConfigurationConstants.OptionsGroup ? "Options" : "Pad1"));
        return Localization.TryGetString(key, System.Globalization.CultureInfo.CurrentUICulture, out var value) ? value : key;
    }
}
