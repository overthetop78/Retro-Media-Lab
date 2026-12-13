using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Enums;
using CommonControllerFunctions = RetroMediaLab.Emulation.Coleco.Common.Functions.ControllerFunctions;
namespace RetroMediaLab.Emulation.Coleco.Common.Machines.Common.Functions;

internal static class InputSettingsFunctions
{
    internal static IReadOnlyList<PeripheralCategory> Peripherals(MachineConfiguration configuration) => new Engine().Adapter(configuration.Core) is IEmulatorControllerAdapter mapper ? mapper.GetPeripherals(configuration) : [];

    internal static IReadOnlyDictionary<string, EmulationKey> KeyboardDefaults { get; } = new Dictionary<string, EmulationKey>
    {
        ["Smart1"] = EmulationKey.F1,
        ["Smart2"] = EmulationKey.F2,
        ["Smart3"] = EmulationKey.F3,
        ["Smart4"] = EmulationKey.F4,
        ["Smart5"] = EmulationKey.F5,
        ["Smart6"] = EmulationKey.F6,
        ["Undo"] = EmulationKey.F7,
        ["WildCard"] = EmulationKey.F8,
        ["Move"] = EmulationKey.PageUp,
        ["Store"] = EmulationKey.PageDown,
        ["Clear"] = EmulationKey.End,
        ["Print"] = EmulationKey.F10
    };

    internal static IReadOnlyDictionary<string, string> KeyboardBindings(InputConfiguration input, MachineModel model) =>
        model != MachineModel.Adam ? new Dictionary<string, string>() : KeyboardDefaults.ToDictionary(pair => pair.Key, pair => input.KeyboardBindings?.GetValueOrDefault(pair.Key, pair.Value.ToString()) ?? pair.Value.ToString());

    internal static IReadOnlyList<InputBindingDefinition> Definitions(PeripheralCategory peripheral)
    {
        if (peripheral == PeripheralCategory.None) return [];
        var actions = ControllerActionConstants.All.Where(action => (action is not ("Purple" or "Blue") || peripheral == PeripheralCategory.SuperAction) && (action is not ("SpinnerLeft" or "SpinnerRight") || peripheral is not PeripheralCategory.Standard));
        return actions.Select(action => new InputBindingDefinition(action,
            action is "Up" or "Down" or "Left" or "Right" ? "Emulation.Controller.Action." + action : "Emulation.Coleco.Action." + action,
            string.Empty, action.StartsWith("Keypad", StringComparison.Ordinal) ? action[6..] : action == "Star" ? "*" : action == "Pound" ? "#" : null)
        {
            OppositeDirectionId = action switch
            {
                ControllerActionConstants.Up => ControllerActionConstants.Down,
                ControllerActionConstants.Down => ControllerActionConstants.Up,
                ControllerActionConstants.Left => ControllerActionConstants.Right,
                ControllerActionConstants.Right => ControllerActionConstants.Left,
                ControllerActionConstants.SpinnerLeft => ControllerActionConstants.SpinnerRight,
                ControllerActionConstants.SpinnerRight => ControllerActionConstants.SpinnerLeft,
                _ => null
            }
        }).ToArray();
    }

    private static readonly IReadOnlyDictionary<EmulationControllerVisualControl, string> VisualCommands = new Dictionary<EmulationControllerVisualControl, string>
    {
        [EmulationControllerVisualControl.DirectionUp] = "Up",
        [EmulationControllerVisualControl.DirectionDown] = "Down",
        [EmulationControllerVisualControl.DirectionLeft] = "Left",
        [EmulationControllerVisualControl.DirectionRight] = "Right",
        [EmulationControllerVisualControl.PrimaryAction] = "FireLeft",
        [EmulationControllerVisualControl.SecondaryAction] = "FireRight",
        [EmulationControllerVisualControl.Key1] = "Keypad1",
        [EmulationControllerVisualControl.Key2] = "Keypad2",
        [EmulationControllerVisualControl.Key3] = "Keypad3",
        [EmulationControllerVisualControl.Key4] = "Keypad4",
        [EmulationControllerVisualControl.Key5] = "Keypad5",
        [EmulationControllerVisualControl.Key6] = "Keypad6",
        [EmulationControllerVisualControl.Key7] = "Keypad7",
        [EmulationControllerVisualControl.Key8] = "Keypad8",
        [EmulationControllerVisualControl.Key9] = "Keypad9",
        [EmulationControllerVisualControl.Key0] = "Keypad0",
        [EmulationControllerVisualControl.KeyStar] = "Star",
        [EmulationControllerVisualControl.KeyHash] = "Pound"
    };

    private static string? VisualId(PeripheralCategory peripheral) => peripheral switch
    {
        PeripheralCategory.Standard => PeripheralHardwareIds.ColecoController,
        PeripheralCategory.Driving => PeripheralHardwareIds.ColecoDrivingController,
        PeripheralCategory.SuperAction => PeripheralHardwareIds.ColecoSuperActionController,
        PeripheralCategory.Roller => PeripheralHardwareIds.ColecoRollerController,
        _ => null
    };

    private static readonly IReadOnlyDictionary<EmulationControllerVisualControl, string> DrivingVisualCommands = new Dictionary<EmulationControllerVisualControl, string>
    {
        [EmulationControllerVisualControl.DirectionLeft] = ControllerActionConstants.SpinnerLeft,
        [EmulationControllerVisualControl.DirectionRight] = ControllerActionConstants.SpinnerRight,
        [EmulationControllerVisualControl.PrimaryAction] = ControllerActionConstants.FireLeft
    };

    private static readonly IReadOnlyDictionary<EmulationControllerVisualControl, string> SuperActionVisualCommands =
        VisualCommands.Where(pair => pair.Key is not (EmulationControllerVisualControl.PrimaryAction or EmulationControllerVisualControl.SecondaryAction))
            .Concat(new Dictionary<EmulationControllerVisualControl, string>
            {
                [EmulationControllerVisualControl.StickLeft] = ControllerActionConstants.SpinnerLeft,
                [EmulationControllerVisualControl.StickRight] = ControllerActionConstants.SpinnerRight,
                [EmulationControllerVisualControl.TertiaryAction] = ControllerActionConstants.Purple,
                [EmulationControllerVisualControl.QuaternaryAction] = ControllerActionConstants.Blue
            }).ToDictionary(pair => pair.Key, pair => pair.Value);

    private static IReadOnlyDictionary<EmulationControllerVisualControl, string> RollerVisualCommands(int port) => new Dictionary<EmulationControllerVisualControl, string>
    {
        [port == ControllerConstants.FirstPort ? EmulationControllerVisualControl.StickLeft : EmulationControllerVisualControl.StickUp] = ControllerActionConstants.SpinnerLeft,
        [port == ControllerConstants.FirstPort ? EmulationControllerVisualControl.StickRight : EmulationControllerVisualControl.StickDown] = ControllerActionConstants.SpinnerRight,
        [port == ControllerConstants.FirstPort ? EmulationControllerVisualControl.PrimaryAction : EmulationControllerVisualControl.TertiaryAction] = ControllerActionConstants.FireLeft,
        [port == ControllerConstants.FirstPort ? EmulationControllerVisualControl.SecondaryAction : EmulationControllerVisualControl.QuaternaryAction] = ControllerActionConstants.FireRight
    };

    private static IReadOnlyDictionary<EmulationControllerVisualControl, string>? CommandsForVisual(PeripheralCategory category, int port, IReadOnlyList<InputBindingDefinition> definitions)
    {
        var commands = category switch
        {
            PeripheralCategory.Standard => VisualCommands,
            PeripheralCategory.Driving => DrivingVisualCommands,
            PeripheralCategory.SuperAction => SuperActionVisualCommands,
            PeripheralCategory.Roller => RollerVisualCommands(port),
            _ => null
        };
        return commands?.Where(pair => definitions.Any(definition => definition.Id == pair.Value)).ToDictionary(pair => pair.Key, pair => pair.Value);
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<InputBindingDefinition>>? BindingsForVisual(PeripheralCategory category, int port, IReadOnlyList<InputBindingDefinition> definitions)
    {
        if (category is not (PeripheralCategory.Driving or PeripheralCategory.SuperAction or PeripheralCategory.Roller) || VisualId(category) is not { } visualId) return null;
        var visibleDefinitions = category == PeripheralCategory.Driving
            ? definitions.Where(definition => DrivingVisualCommands.Values.Contains(definition.Id, StringComparer.Ordinal)) : definitions;
        return new Dictionary<string, IReadOnlyList<InputBindingDefinition>>
        {
            [visualId] = visibleDefinitions.Select(definition =>
            {
                if (category == PeripheralCategory.Driving && definition.Id == ControllerActionConstants.FireLeft)
                    return definition with { DisplayResourceKey = "Controllers.Throttle" };
                if (category == PeripheralCategory.Roller && port != ControllerConstants.FirstPort)
                {
                    if (definition.Id == ControllerActionConstants.SpinnerLeft) return definition with { DisplayResourceKey = "Emulation.Controller.Action.Up" };
                    if (definition.Id == ControllerActionConstants.SpinnerRight) return definition with { DisplayResourceKey = "Emulation.Controller.Action.Down" };
                }
                return definition;
            }).ToArray()
        };
    }

    internal static EmulationInputSettings Describe(MachineConfiguration configuration)
    {
        var keyboard = configuration.Model == MachineModel.Adam ? new EmulationInputBindingSet(
            (new Engine().SelectedAdapter(configuration)?.GetKeyboardDefinitions(configuration) ?? KeyboardDefinitions(configuration)),
            configuration.Input.KeyboardBindings ?? new Dictionary<string, string>(), EmulationInputSource.Keyboard | EmulationInputSource.Mouse | EmulationInputSource.Controller) : null;
        var mapper = new Engine().Adapter(configuration.Core) as IEmulatorControllerAdapter;
        var ports = Enumerable.Range(0, CommonControllerFunctions.PortCount(configuration)).Select(index =>
        {
            var choices = (mapper?.GetPeripherals(configuration) ?? []).Select(category =>
            {
                var definitions = mapper?.DescribeInput(configuration, index, category).Select(action => action.Definition).ToArray() ?? [];
                return new EmulationControllerChoice(category.ToString(),
                    category == PeripheralCategory.None ? "Emulation.Controller.None" : "Emulation.Coleco.Controller." + category,
                    BindingDefinitions: definitions,
                    CompatibleVisualIds: VisualId(category) is { } visualId ? [visualId] : [],
                    DefaultVisualId: VisualId(category),
                    VisualCommandIds: CommandsForVisual(category, index, definitions),
                    VisualBindingDefinitions: BindingsForVisual(category, index, definitions))
                {
                    Category = category switch
                    {
                        PeripheralCategory.None => PeripheralHardwareCategory.None,
                        PeripheralCategory.Standard => PeripheralHardwareCategory.Gamepad,
                        PeripheralCategory.SuperAction or PeripheralCategory.Paddle => PeripheralHardwareCategory.Joystick,
                        PeripheralCategory.Roller => PeripheralHardwareCategory.PointingDevice,
                        PeripheralCategory.Driving => PeripheralHardwareCategory.RacingSimulation,
                        _ => PeripheralHardwareCategory.Unspecified
                    }
                };
            }).ToArray();
            var binding = configuration.Input.Controllers?.FirstOrDefault(item => item.Port == index);
            var peripheral = binding?.Peripheral ?? PeripheralCategory.Standard;
            return new EmulationControllerPort(index + 1, choices, peripheral.ToString(), binding?.DeviceId,
                new(mapper?.DescribeInput(configuration, index, peripheral).Select(action => action.Definition).ToArray() ?? [], binding?.Mappings ?? new Dictionary<string, string>(), EmulationInputSource.Keyboard | EmulationInputSource.Mouse | EmulationInputSource.Controller, true),
                binding?.DeadZonePercent ?? ControllerConstants.DefaultDeadZonePercent, binding?.VisualId)
            { BindingProfiles = binding?.BindingProfiles ?? [], OutputBindings = binding?.OutputBindings ?? new Dictionary<string, EmulationControllerOutputBinding>() };
        }).ToArray();
        return new(keyboard, null, ports);
    }

    internal static MachineConfiguration Apply(MachineConfiguration configuration, EmulationInputSettings settings)
    {
        var controllers = settings.ControllerPorts.Select(port =>
        {
            if (!Enum.TryParse<PeripheralCategory>(port.SelectedControllerId, out var peripheral)
                || !Peripherals(configuration).Contains(peripheral)) throw new ArgumentException(nameof(settings));
            return new ControllerBinding(port.Number - 1, peripheral, port.PhysicalDeviceId, port.Bindings.Values, port.DeadZonePercent, port.VisualId, OutputBindings: port.OutputBindings) { BindingProfiles = port.BindingProfiles };
        }).ToArray();
        var result = configuration with { Input = new(settings.Keyboard?.Values ?? configuration.Input.KeyboardBindings, controllers) };
        ConfigurationFunctions.Validate(result);
        return new Engine().SelectedAdapter(result)?.ApplyInputConfiguration(result) ?? result;
    }

    /// <summary>Décrit les touches du clavier principal selon les règles matérielles déjà utilisées.</summary>
    /// <param name="configuration">Profil et associations empruntés à consulter.</param>
    /// <returns>Définitions de clavier du profil ; liste vide sans clavier pris en charge.</returns>
    internal static IReadOnlyList<InputBindingDefinition> KeyboardDefinitions(MachineConfiguration configuration) { return configuration.Model == MachineModel.Adam ? KeyboardDefaults.Select(pair => new InputBindingDefinition(pair.Key, "Emulation.Coleco.Key." + pair.Key, pair.Value.ToString(), pair.Key.StartsWith("Smart", StringComparison.Ordinal) ? "Smart " + pair.Key[5..] : null)).ToArray() : []; }
}
