using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Enums;
using CommonControllerFunctions = RetroMediaLab.Emulation.Bandai.Common.Functions.ControllerFunctions;
namespace RetroMediaLab.Emulation.Bandai.Common.Machines.Common.Functions;

internal static class InputSettingsFunctions
{
    internal static EmulationInputSettings Describe(MachineConfiguration configuration)
    {
        var peripheral = ConfigurationFunctions.DefaultPeripheral(configuration.Model);
        var current = configuration.Input.Controllers?.SingleOrDefault();
        var definitions = Definitions(configuration.Model);
        var visualId = configuration.Model switch
        {
            MachineModel.WonderSwan => PeripheralHardwareIds.BandaiWonderSwan,
            MachineModel.WonderSwanColor => PeripheralHardwareIds.BandaiWonderSwanColor,
            MachineModel.SwanCrystal => PeripheralHardwareIds.BandaiSwanCrystal,
            MachineModel.Playdia => PeripheralHardwareIds.NintendoNesPad,
            MachineModel.TamagotchiP1 => PeripheralHardwareIds.BandaiTamagotchiP1,
            _ => throw new ArgumentOutOfRangeException(nameof(configuration))
        };
        EmulationControllerChoice[] choices =
        [
            new(peripheral.ToString(), configuration.Model == MachineModel.Playdia ? "Controllers.Enum.Gamepad" : SettingsConstants.ResourceControllerPrefix + peripheral,
                InvariantDisplayValue: configuration.Model == MachineModel.Playdia ? null : peripheral.ToString(),
                BindingDefinitions: definitions, CompatibleVisualIds: [visualId], DefaultVisualId: visualId,
                VisualCommandIds: VisualCommands(configuration.Model),
                VisualBindingDefinitions: new Dictionary<string, IReadOnlyList<InputBindingDefinition>> { [visualId] = definitions }) { Category = PeripheralHardwareCategory.Gamepad }
        ];
        var port = new EmulationControllerPort(ControllerConstants.FirstPort + BufferConstants.IndexIncrement,
            choices, peripheral.ToString(), current?.DeviceId,
            new EmulationInputBindingSet(definitions, current?.Mappings ?? new Dictionary<string, string>(), EmulationInputSource.Keyboard | EmulationInputSource.Mouse | EmulationInputSource.Controller, true),
            current?.DeadZonePercent ?? ControllerConstants.DefaultDeadZonePercent, visualId) { BindingProfiles = current?.BindingProfiles ?? [], OutputBindings = current?.OutputBindings ?? new Dictionary<string, EmulationControllerOutputBinding>() };
        return new(null, null, Enumerable.Range(ControllerConstants.FirstPort, CommonControllerFunctions.PortCount(configuration)).Select(index => port with { Number = index + BufferConstants.IndexIncrement }).ToArray());
    }

    internal static MachineConfiguration Apply(MachineConfiguration configuration, EmulationInputSettings settings)
    {
        var controllers = settings.ControllerPorts.Select(port =>
        {
            if (!Enum.TryParse<PeripheralCategory>(port.SelectedControllerId, true, out var peripheral)
                || peripheral != ConfigurationFunctions.DefaultPeripheral(configuration.Model))
                throw new ArgumentException(ErrorMessages.UnsupportedControllerDevice, nameof(settings));
            return new ControllerBinding(port.Number - BufferConstants.IndexIncrement, peripheral, port.PhysicalDeviceId, port.Bindings.Values, port.DeadZonePercent, port.VisualId, OutputBindings: port.OutputBindings) { BindingProfiles = port.BindingProfiles };
        }).ToArray();
        var result = configuration with { Input = new InputConfiguration(controllers) };
        ConfigurationFunctions.Validate(result);
        return new Engine().SelectedAdapter(result)?.ApplyInputConfiguration(result) ?? result;
    }

    private static IReadOnlyList<InputBindingDefinition> Definitions(MachineModel model) =>
        InputSnapshotDictionary.ForModel(model).Keys.Select(action => new InputBindingDefinition(
            action, action switch
            {
                "Up" or "Down" or "Left" or "Right" => "Emulation.Controller.Action." + action,
                "Execute" => "Common.Execute",
                "Cancel" => "Common.Cancel",
                _ => SettingsConstants.ResourceActionPrefix + action
            },
            string.Empty, action switch
            {
                "X1" => "X ↑", "X2" => "X →", "X3" => "X ↓", "X4" => "X ←",
                "Y1" => "Y ↑", "Y2" => "Y →", "Y3" => "Y ↓", "Y4" => "Y ←",
                "A" or "B" or "Start" or "Select" => action,
                _ => null
            })).ToArray();

    private static IReadOnlyDictionary<EmulationControllerVisualControl, string> VisualCommands(MachineModel model)
    {
        if (model == MachineModel.TamagotchiP1) return new Dictionary<EmulationControllerVisualControl, string>
        {
            [EmulationControllerVisualControl.Option] = EmulationControllerCommandIds.Select,
            [EmulationControllerVisualControl.PrimaryAction] = InputSnapshotFunctionsConstants.Execute,
            [EmulationControllerVisualControl.SecondaryAction] = InputSnapshotFunctionsConstants.Cancel
        };
        if (model == MachineModel.Playdia) return new Dictionary<EmulationControllerVisualControl, string>
        {
            [EmulationControllerVisualControl.DirectionUp] = EmulationControllerCommandIds.Up,
            [EmulationControllerVisualControl.DirectionDown] = EmulationControllerCommandIds.Down,
            [EmulationControllerVisualControl.DirectionLeft] = EmulationControllerCommandIds.Left,
            [EmulationControllerVisualControl.DirectionRight] = EmulationControllerCommandIds.Right,
            [EmulationControllerVisualControl.PrimaryAction] = EmulationControllerCommandIds.B,
            [EmulationControllerVisualControl.SecondaryAction] = EmulationControllerCommandIds.A,
            [EmulationControllerVisualControl.Start] = EmulationControllerCommandIds.Start,
            [EmulationControllerVisualControl.Option] = EmulationControllerCommandIds.Select
        };
        return new Dictionary<EmulationControllerVisualControl, string>
        {
            [EmulationControllerVisualControl.DirectionUp] = InputSnapshotFunctionsConstants.X1,
            [EmulationControllerVisualControl.DirectionRight] = InputSnapshotFunctionsConstants.X2,
            [EmulationControllerVisualControl.DirectionDown] = InputSnapshotFunctionsConstants.X3,
            [EmulationControllerVisualControl.DirectionLeft] = InputSnapshotFunctionsConstants.X4,
            [EmulationControllerVisualControl.CUp] = InputSnapshotFunctionsConstants.Y1,
            [EmulationControllerVisualControl.CRight] = InputSnapshotFunctionsConstants.Y2,
            [EmulationControllerVisualControl.CDown] = InputSnapshotFunctionsConstants.Y3,
            [EmulationControllerVisualControl.CLeft] = InputSnapshotFunctionsConstants.Y4,
            [EmulationControllerVisualControl.PrimaryAction] = EmulationControllerCommandIds.A,
            [EmulationControllerVisualControl.SecondaryAction] = EmulationControllerCommandIds.B,
            [EmulationControllerVisualControl.Start] = EmulationControllerCommandIds.Start
        };
    }
}
