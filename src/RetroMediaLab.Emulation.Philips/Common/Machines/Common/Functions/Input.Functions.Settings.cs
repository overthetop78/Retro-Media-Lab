using RetroMediaLab.Emulation.Enums;
using CommonControllerFunctions = RetroMediaLab.Emulation.Philips.Common.Functions.ControllerFunctions;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Philips.Common.Machines.P2000.Dictionaries;

namespace RetroMediaLab.Emulation.Philips.Common.Machines.Common.Functions;

internal static class InputSettingsFunctions
{
    internal static IReadOnlyList<PeripheralCategory> Peripherals(MachineConfiguration configuration) => new Engine().Adapter(configuration.Core) is IEmulatorControllerAdapter mapper ? mapper.GetPeripherals(configuration) : [];
    private static string ControllerResource(PeripheralCategory peripheral) => peripheral switch
    {
        PeripheralCategory.Joystick => "Controllers.Enum.Joystick",
        PeripheralCategory.Mouse => "Emulation.Tab.Mouse",
        PeripheralCategory.None => "Emulation.Controller.None",
        _ => "Emulation.Philips.Controller." + peripheral
    };

    internal static PeripheralCategory DefaultPeripheral(MachineModel model) => ConfigurationFunctions.Family(model) == MachineFamily.Cdi ? PeripheralCategory.CdiGamepad : PeripheralCategory.Joystick;
    internal static IReadOnlyDictionary<string, string> KeyboardBindings(InputConfiguration input, MachineModel model) =>
        ConfigurationFunctions.Family(model) == MachineFamily.P2000
            ? EmulationSdk.InputProcessing.ResolveBindings(P2000KeyboardDictionary.Definitions, input.KeyboardBindings)
            : new Dictionary<string, string>();

    internal static EmulationInputSettings Describe(MachineConfiguration configuration)
    {
        var keyboard = configuration.Family == MachineFamily.P2000 ? new EmulationInputBindingSet((new Engine().SelectedAdapter(configuration)?.GetKeyboardDefinitions(configuration) ?? P2000KeyboardDictionary.Definitions), configuration.Input.KeyboardBindings ?? new Dictionary<string, string>(),
            EmulationInputSource.Keyboard | EmulationInputSource.Mouse | EmulationInputSource.Controller) : null;
        var ports = Enumerable.Range(ControllerConstants.FirstPort, CommonControllerFunctions.PortCount(configuration))
            .Select(port =>
            {
                var binding = configuration.Input.Controllers?.FirstOrDefault(item => item.Port == port);
                var peripheral = binding?.Peripheral ?? DefaultPeripheral(configuration.Model);
                var choices = Peripherals(configuration).Select(category => new EmulationControllerChoice(category.ToString(),
                    ControllerResource(category),
                    BindingDefinitions: InputSnapshotDictionary.Actions(configuration, port, category).Select(action => action.Definition).ToArray(),
                    CompatibleVisualIds: ControllerVisualDictionary.VisualId(category) is { } visualId ? [visualId] : [],
                    DefaultVisualId: ControllerVisualDictionary.VisualId(category),
                    VisualCommandIds: ControllerVisualDictionary.Commands(category))
                {
                    Category = category switch
                    {
                        PeripheralCategory.None => PeripheralHardwareCategory.None,
                        PeripheralCategory.Joystick => PeripheralHardwareCategory.Joystick,
                        PeripheralCategory.CdiGamepad => PeripheralHardwareCategory.Gamepad,
                        PeripheralCategory.Mouse or PeripheralCategory.LightGun => PeripheralHardwareCategory.PointingDevice,
                        _ => throw new ArgumentOutOfRangeException(nameof(category))
                    }
                }).ToArray();
                return new EmulationControllerPort(port + 1, choices, peripheral.ToString(), binding?.DeviceId,
                    new(InputSnapshotDictionary.Actions(configuration, port, peripheral).Select(action => action.Definition).ToArray(),
                        binding?.Mappings ?? new Dictionary<string, string>(),
                        EmulationInputSource.Keyboard | EmulationInputSource.Mouse | EmulationInputSource.Controller, true),
                    binding?.DeadZonePercent ?? ControllerConstants.DefaultDeadZonePercent, binding?.VisualId) { BindingProfiles = binding?.BindingProfiles ?? [], OutputBindings = binding?.OutputBindings ?? new Dictionary<string, EmulationControllerOutputBinding>() };
            }).ToArray();
        return new(keyboard, null, ports);
    }
    internal static MachineConfiguration Apply(MachineConfiguration configuration, EmulationInputSettings settings)
    {
        var count = CommonControllerFunctions.PortCount(configuration);
        if (EmulationSdk.InputProcessing.HasInvalidControllerPortNumbers(settings, count)
            || settings.Mouse is not null || (configuration.Family != MachineFamily.P2000 && settings.Keyboard?.Values.Count > 0))
            throw new ArgumentException(nameof(settings));
        var controllers = EmulationSdk.InputProcessing.CreateControllerBindings<PeripheralCategory, ControllerBinding>(
            settings,
            (index, peripheral) => Peripherals(configuration).Contains(peripheral),
            static (port, peripheral, mappings) => new(port.Number - 1, peripheral, port.PhysicalDeviceId, mappings, port.DeadZonePercent, port.VisualId, OutputBindings: port.OutputBindings) { BindingProfiles = port.BindingProfiles });
        var result = configuration with { Input = new(settings.Keyboard?.Values, controllers) };
        ConfigurationFunctions.Validate(result);
        return new Engine().SelectedAdapter(result)?.ApplyInputConfiguration(result) ?? result;
    }
    internal static void Validate(MachineConfiguration configuration)
    {
        if (configuration.Family == MachineFamily.P2000) P2000KeyboardDictionary.Validate(configuration.Input.KeyboardBindings);
        else if (configuration.Input.KeyboardBindings?.Count > 0) throw new ArgumentException(nameof(configuration.Input));
        foreach (var binding in configuration.Input.Controllers ?? [])
        {
            if (!Peripherals(configuration).Contains(binding.Peripheral)) throw new ArgumentException(nameof(configuration.Input));
            var ids = InputSnapshotDictionary.Actions(configuration, binding.Port, binding.Peripheral).Select(action => action.Id).ToHashSet(StringComparer.Ordinal);
            if (EmulationSdk.InputProcessing.HasInvalidBindings(binding.Mappings, ids, EmulationSdk.InputProcessing.IsValidSourcePrefix)) throw new ArgumentException(nameof(configuration.Input));
        }
    }

    /// <summary>Décrit les touches du clavier principal selon les règles matérielles déjà utilisées.</summary>
    /// <param name="configuration">Profil et associations empruntés à consulter.</param>
    /// <returns>Définitions de clavier du profil ; liste vide sans clavier pris en charge.</returns>
    internal static IReadOnlyList<InputBindingDefinition> KeyboardDefinitions(MachineConfiguration configuration) { return configuration.Family == MachineFamily.P2000 ? P2000KeyboardDictionary.Definitions : []; }
}
