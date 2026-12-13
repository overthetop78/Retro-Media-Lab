using RetroMediaLab.Emulation.Enums;
using CommonControllerFunctions = RetroMediaLab.Emulation.Snk.Common.Functions.ControllerFunctions;
using RetroMediaLab.Emulation;
namespace RetroMediaLab.Emulation.Snk.Common.Machines.Common.Functions;
internal static class InputSettingsFunctions
{
    internal static IReadOnlyList<PeripheralCategory> Peripherals(Emulator core)
    {
        if (!Enum.IsDefined(core))
            throw new ArgumentOutOfRangeException(nameof(core));
        IEnumerable<MachineModel> models = core == Emulator.None ? Enum.GetValues<MachineModel>() : EmulatorCatalog.Get(core).MachineIds.Select(Enum.Parse<MachineModel>);
        return models.SelectMany(Choices).Distinct().ToArray();
    }

    internal static PeripheralCategory DefaultPeripheral(MachineModel model) => model switch
    {
        MachineModel.NeoGeoPocket => PeripheralCategory.NeoGeoPocket,
        MachineModel.NeoGeoPocketColor => PeripheralCategory.NeoGeoPocketColor,
        MachineModel.NeoGeoCd or MachineModel.NeoGeoCdz => PeripheralCategory.NeoGeoCdPad,
        MachineModel.NeoGeoAes or MachineModel.NeoGeoMvs => PeripheralCategory.NeoGeoArcadeStick,
        _ => throw new ArgumentOutOfRangeException(nameof(model))
    };
    private static IReadOnlyList<PeripheralCategory> Choices(MachineModel model) => model switch
    {
        MachineModel.NeoGeoPocket => [PeripheralCategory.NeoGeoPocket],
        MachineModel.NeoGeoPocketColor => [PeripheralCategory.NeoGeoPocketColor],
        MachineModel.NeoGeoAes or MachineModel.NeoGeoMvs or MachineModel.NeoGeoCd or MachineModel.NeoGeoCdz => [PeripheralCategory.NeoGeoArcadeStick, PeripheralCategory.NeoGeoCdPad],
        _ => throw new ArgumentOutOfRangeException(nameof(model))
    };
    internal static bool SupportsPeripheral(MachineConfiguration configuration, int port, PeripheralCategory peripheral) => port >= ControllerConstants.FirstPort && port < CommonControllerFunctions.PortCount(configuration) && Choices(configuration.Model).Contains(peripheral);
    internal static EmulationInputSettings Describe(MachineConfiguration configuration)
    {
        var ports = Enumerable.Range(ControllerConstants.FirstPort, CommonControllerFunctions.PortCount(configuration)).Select(port =>
        {
            var binding = configuration.Input.Controllers?.FirstOrDefault(item => item.Port == port);
            var peripheral = binding?.Peripheral ?? DefaultPeripheral(configuration.Model);
            var choices = Choices(configuration.Model).Select(category => new EmulationControllerChoice(
                    category.ToString(),
                    "Emulation.Snk.Controller." + category,
                    BindingDefinitions: ControllerCatalog.Actions(configuration.Model, category).Select(action => action.Definition).ToArray(),
                    CompatibleVisualIds: ControllerVisualDictionary.VisualIds(category),
                    DefaultVisualId: ControllerVisualDictionary.DefaultVisualId(category),
                    VisualCommandIds: ControllerVisualDictionary.Commands(category)
                )
                {
                    Category = category switch
                    {
                        PeripheralCategory.None => PeripheralHardwareCategory.None,
                        PeripheralCategory.NeoGeoArcadeStick => PeripheralHardwareCategory.Joystick,
                        PeripheralCategory.NeoGeoCdPad or PeripheralCategory.NeoGeoPocket or PeripheralCategory.NeoGeoPocketColor => PeripheralHardwareCategory.Gamepad,
                        _ => throw new ArgumentOutOfRangeException(nameof(category))
                    }
                }).ToArray();
            return new EmulationControllerPort(
                port + 1,
                choices,
                peripheral.ToString(),
                binding?.DeviceId,
                new(
                    ControllerCatalog.Actions(configuration.Model, peripheral).Select(action => action.Definition).ToArray(),
                    binding?.Mappings ?? new Dictionary<string, string>(),
                    EmulationInputSource.Keyboard | EmulationInputSource.Mouse | EmulationInputSource.Controller,
                    true
                ),
                binding?.DeadZonePercent ?? ControllerConstants.DefaultDeadZonePercent,
                binding?.VisualId
            ) { BindingProfiles = binding?.BindingProfiles ?? [], OutputBindings = binding?.OutputBindings ?? new Dictionary<string, EmulationControllerOutputBinding>() };
        }).ToArray();
        return new(null, null, ports);
    }

    internal static MachineConfiguration Apply(MachineConfiguration configuration, EmulationInputSettings settings)
    {
        var count = CommonControllerFunctions.PortCount(configuration);
        if (settings.Keyboard is not null || settings.Mouse is not null || EmulationSdk.InputProcessing.HasInvalidControllerPortNumbers(settings, count))
            throw new ArgumentException(nameof(settings));
        var controllers = EmulationSdk.InputProcessing.CreateControllerBindings<PeripheralCategory, ControllerBinding>(
            settings,
            (index, peripheral) => SupportsPeripheral(configuration, index, peripheral),
            static (port, peripheral, mappings) => new(port.Number - 1, peripheral, port.PhysicalDeviceId, mappings, port.DeadZonePercent, port.VisualId, OutputBindings: port.OutputBindings) { BindingProfiles = port.BindingProfiles });
        var result = configuration with
        {
            Input = configuration.Input with
            {
                Controllers = controllers
            }
        };
        ConfigurationFunctions.Validate(result);
        return new Engine().SelectedAdapter(result)?.ApplyInputConfiguration(result) ?? result;
    }

    internal static void Validate(MachineConfiguration configuration)
    {
        foreach (var binding in configuration.Input.Controllers ?? [])
        {
            if (!SupportsPeripheral(configuration, binding.Port, binding.Peripheral))
                throw new ArgumentException(nameof(configuration.Input));
            var ids = ControllerCatalog.Actions(configuration.Model, binding.Peripheral).Select(action => action.Id).ToHashSet(StringComparer.Ordinal);
            if (EmulationSdk.InputProcessing.HasInvalidBindings(binding.Mappings, ids, CommonControllerFunctions.IsValidBinding))
                throw new ArgumentException(nameof(configuration.Input));
            if (!string.IsNullOrEmpty(binding.VisualId) && !ControllerVisualDictionary.VisualIds(binding.Peripheral).Contains(binding.VisualId, StringComparer.Ordinal))
                throw new ArgumentException(nameof(configuration.Input));
        }
    }
}
