using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Enums;
using CommonControllerFunctions = RetroMediaLab.Emulation.Sega.Common.Functions.ControllerFunctions;
using RetroMediaLab.Emulation;
namespace RetroMediaLab.Emulation.Sega.Common.Machines.Common.Functions;

internal static partial class InputSettingsFunctions
{
    private const string TerebiStylusAction = "TerebiStylusPress";
    internal static bool SupportsTerebiStylus(MachineConfiguration configuration) =>
        configuration.Model == ModelConstants.Sg1000 && configuration.EmulatorId == Emulators.SegaEmu.Constants.CoreConstants.Id;

    internal static bool UsesDreamcastMapleInput(MachineConfiguration configuration) =>
        configuration.Model == ModelConstants.Dreamcast && configuration.EmulatorId == Emulators.SegaEmu.Constants.CoreConstants.Id;

    internal static bool HasMaplePeripheral(MachineConfiguration configuration, PeripheralCategory peripheral) =>
        configuration.Input?.Controllers?.Any(binding => (uint)binding.Port < 4 && binding.Peripheral == peripheral) == true;

    internal static EmulationInputSettings Describe(MachineConfiguration configuration)
    {
        var model = ModelCatalog.Get(configuration.Model);
        var input = configuration.Input ?? new InputConfiguration();
        bool maple = UsesDreamcastMapleInput(configuration);
        bool hasKeyboard = maple ? HasMaplePeripheral(configuration, PeripheralCategory.SegaDreamcastKeyboard) : model.HasKeyboard;
        bool hasMouse = !maple && model.MouseButtonCount > 0;
        EmulationInputBindingSet? keyboard = null;
        if (hasKeyboard)
        {
            keyboard = maple
                ? new EmulationInputBindingSet(KeyboardDefinitions(configuration), input.KeyboardBindings ?? new Dictionary<string, string>(),
                    EmulationInputSource.Keyboard | EmulationInputSource.Controller | EmulationInputSource.Mouse,
                    DefaultVisualId: PeripheralHardwareIds.DreamcastKeyboard)
                : new EmulationInputBindingSet(
                    new Engine().SelectedAdapter(configuration)?.GetKeyboardDefinitions(configuration) ?? KeyboardDefinitions(configuration),
                    input.KeyboardBindings ?? EmulationSdk.InputProcessing.ToStrings(input.KeyboardMappings),
                    EmulationInputSource.Keyboard | EmulationInputSource.Mouse | EmulationInputSource.Controller);
        }
        var mouseDefinitions = maple && HasMaplePeripheral(configuration, PeripheralCategory.SegaDreamcastMouse)
            ? MouseDefinitions().Append(Definition(nameof(MouseAction.MiddleButton), SegaInputCommandIds.ResourceMouseMiddle, InputSettingsFunctionsConstants.MouseMiddle)).ToArray()
            : MouseDefinitions();
        var mouse = hasMouse ? new EmulationInputBindingSet(mouseDefinitions, EmulationSdk.InputProcessing.MouseBindings(input.MouseButtonMappings, MouseAction.None), EmulationInputSource.Mouse | EmulationInputSource.Keyboard | EmulationInputSource.Controller, true) : null;
        if (SupportsTerebiStylus(configuration))
            mouse = new EmulationInputBindingSet(
                [new InputBindingDefinition(TerebiStylusAction, SegaInputCommandIds.ResourcePrefix + SegaInputCommandIds.Pen, InputSettingsFunctionsConstants.MouseLeft),
                    .. SegaSpecializedInputCommands.Definitions(PeripheralCategory.SegaTerebiOekaki)!
                        .Where(definition => definition.OppositeDirectionId is not null)],
                new Dictionary<string, string>(input.MouseBindings ?? new Dictionary<string, string>())
                { [TerebiStylusAction] = input.TerebiStylusBinding ?? InputSettingsFunctionsConstants.MouseLeft },
                EmulationInputSource.Mouse | EmulationInputSource.Keyboard | EmulationInputSource.Controller, true);
        var configured = input.Controllers ?? [];
        var topology = SegaInputTopology.Applies(configuration) ? SegaInputTopology.Ports(configuration) : null;
        var ports = Enumerable.Range(0, CommonControllerFunctions.PortCount(configuration)).Select(index =>
        {
            int identity = topology is null ? index : topology[index].Index;
            var current = configured.FirstOrDefault(item => item.Port == identity);
            var choices = topology is null ? ControllerCatalog.Types(model).Where(type => type != PeripheralCategory.SegaSaturnMultitap).ToArray()
                : SegaInputTopology.Choices(configuration, topology[index]);
            var selected = current?.Peripheral ?? topology?.ElementAtOrDefault(index).Peripheral ?? PeripheralCategory.Automatic;
            var type = choices.Contains(selected) ? selected : choices.FirstOrDefault(item => item != PeripheralCategory.None, PeripheralCategory.None);
            var visualId = NormalizeVisualId(type, current?.VisualId);
            return new EmulationControllerPort(identity + 1,
                choices.Select(Choice).ToArray(), type.ToString(),
                current?.DeviceId,
                new EmulationInputBindingSet(SessionControllerDefinitions(configuration, type, identity), current?.Mappings ?? new Dictionary<string, string>(), EmulationInputSource.Keyboard | EmulationInputSource.Mouse | EmulationInputSource.Controller, true),
                DeadZonePercent: current?.DeadZonePercent ?? 0, VisualId: visualId)
            {
                BindingProfiles = current?.BindingProfiles ?? [],
                DisplayNumber = index + 1,
                DisplayName = configuration.Model == ModelConstants.Pico && topology is not null
                    ? SegaInputCommandIds.PicoName
                    : topology is not null && topology[index].Parent == SegaInputTopology.JCartParent
                    ? StorageSettingsFunctionsConstants.JCartPortPrefix + (topology[index].Socket + 1)
                    : topology is not null && topology[index].Parent >= 0
                        ? $"{(char)('A' + topology[index].Parent)}-{topology[index].Socket + 1}" : null,
                OutputBindings = current?.OutputBindings ?? new Dictionary<string, EmulationControllerOutputBinding>()
            };
        }).ToArray();
        return new EmulationInputSettings(keyboard, mouse, ports);
    }

    internal static MachineConfiguration Apply(MachineConfiguration configuration, EmulationInputSettings settings)
    {
        if (settings.ControllerPorts.Any(port => port.DeadZonePercent is < 0 or > 100)) throw new ArgumentOutOfRangeException(nameof(settings), nameof(EmulationControllerPort.DeadZonePercent));
        var current = configuration.Input ?? new InputConfiguration();
        var keyboard = settings.Keyboard?.Values ?? new Dictionary<string, string>();
        var mouse = EmulationSdk.InputProcessing.CreateMouseMappings(settings.Mouse, MouseAction.None) ?? new Dictionary<string, MouseAction>();
        var model = SegaInputTopology.ControllerModel(configuration);
        var changed = settings.ControllerPorts.Select(port => new ControllerBinding(
            port.Number - 1,
            ControllerCatalog.Normalize(model, Enum.TryParse<PeripheralCategory>(port.SelectedControllerId, true, out var type) ? type : PeripheralCategory.None),
            port.PhysicalDeviceId,
            EmulationSdk.InputProcessing.CopyNonEmptyBindings(port.Bindings.Values),
            port.VisualId, OutputBindings: port.OutputBindings, DeadZonePercent: port.DeadZonePercent)
        { BindingProfiles = port.BindingProfiles }).ToArray();
        var controllers = (current.Controllers ?? []).Where(binding => !changed.Any(item => item.Port == binding.Port))
            .Concat(changed).OrderBy(binding => binding.Port).ToArray();
        var adjustedConfiguration = configuration with
        {
            Input = current with
            {
                KeyboardBindings = keyboard,
                KeyboardMappings = EmulationSdk.InputProcessing.ToKeys(keyboard),
                MouseButtonMappings = SupportsTerebiStylus(configuration)
                    || UsesDreamcastMapleInput(configuration) && settings.Mouse is null ? current.MouseButtonMappings : mouse,
                TerebiStylusBinding = SupportsTerebiStylus(configuration)
                    ? settings.Mouse?.Values.GetValueOrDefault(TerebiStylusAction) ?? current.TerebiStylusBinding
                    : current.TerebiStylusBinding,
                MouseBindings = SupportsTerebiStylus(configuration)
                    ? settings.Mouse?.Values.Where(pair => pair.Key != TerebiStylusAction)
                        .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal) ?? current.MouseBindings
                    : current.MouseBindings,
                Controllers = controllers
            }
        };
        SegaInputTopology.Validate(adjustedConfiguration);
        return new Engine().SelectedAdapter(adjustedConfiguration)?.ApplyInputConfiguration(adjustedConfiguration) ?? adjustedConfiguration;
    }

    private static InputBindingDefinition ComputerKey(EmulationKey key, string label, string? defaultBinding = null) =>
        new(key.ToString(), string.Empty, defaultBinding ?? key.ToString(), label);

    private static IReadOnlyList<InputBindingDefinition> SessionControllerDefinitions(MachineConfiguration configuration, PeripheralCategory type, int port)
    {
        bool relative = type is PeripheralCategory.SegaMegaMouse or PeripheralCategory.SegaSportsPad
            or PeripheralCategory.SegaSaturnShuttleMouse or PeripheralCategory.SegaDreamcastMouse;
        bool absolute = type is PeripheralCategory.SegaLightPhaser or PeripheralCategory.SegaMenacer or PeripheralCategory.SegaJustifier
            or PeripheralCategory.SegaGraphicBoard or PeripheralCategory.SegaTerebiOekaki or PeripheralCategory.SegaPico
            or PeripheralCategory.SegaSaturnVirtuaGun or PeripheralCategory.SegaDreamcastLightGun;
        var definitions = ControllerDefinitions(type).Select(definition => definition.OppositeDirectionId is not null
            ? definition with { AxisMode = relative ? EmulationInputAxisMode.Relative : absolute ? EmulationInputAxisMode.Absolute : EmulationInputAxisMode.Analog } : definition).ToArray();
        if (port != 0 || configuration.EmulatorId != Emulators.SegaEmu.Constants.CoreConstants.Id)
            return definitions;

        if (ModelConstants.GetMasterSystemConverter(configuration.Model, configuration.Options) is not null)
            return [.. definitions, new InputBindingDefinition(InputSnapshotFunctionsConstants.ConsolePause,
                string.Empty, string.Empty, SegaInputCommandIds.PauseName)];

        return configuration.Model switch
        {
            ModelConstants.MasterSystem => [.. definitions,
                new InputBindingDefinition(InputSnapshotFunctionsConstants.ConsolePause, string.Empty, string.Empty, SegaInputCommandIds.PauseName),
                new InputBindingDefinition(InputSnapshotFunctionsConstants.ConsoleReset, string.Empty, string.Empty, SegaInputCommandIds.ResetName)],
            ModelConstants.MasterSystemII or ModelConstants.Sg1000 or ModelConstants.MarkIII => [.. definitions,
                new InputBindingDefinition(InputSnapshotFunctionsConstants.ConsolePause, string.Empty, string.Empty, SegaInputCommandIds.PauseName)],
            _ => definitions
        };
    }

    private static IReadOnlyList<InputBindingDefinition> MouseDefinitions() =>
    [
        Definition(nameof(MouseAction.LeftButton), InputSettingsFunctionsConstants.ResourceMouseButtonLeft, InputSettingsFunctionsConstants.MouseLeft),
        Definition(nameof(MouseAction.RightButton), InputSettingsFunctionsConstants.ResourceMouseButtonRight, InputSettingsFunctionsConstants.MouseRight)
    ];

    private static IReadOnlyList<InputBindingDefinition> ControllerDefinitions(PeripheralCategory type)
    {
        if (SegaSpecializedInputCommands.Definitions(type) is { } specialized) return specialized;
        var definitions = DigitalControllerDefinitions(type);
        if (type is PeripheralCategory.SegaSaturnMissionStick or PeripheralCategory.SegaSaturnArcadeRacer)
            definitions = DigitalControllerDefinitions(PeripheralCategory.SegaSaturnController)
                .Where(item => item.Id is not EmulationControllerCommandIds.Up and not EmulationControllerCommandIds.Down
                    and not EmulationControllerCommandIds.Left and not EmulationControllerCommandIds.Right).ToArray();
        if (type == PeripheralCategory.SegaDreamcastFishingController)
            definitions = DigitalControllerDefinitions(PeripheralCategory.SegaDreamcastController)
                .Where(item => item.Id is not EmulationControllerCommandIds.Up and not EmulationControllerCommandIds.Down
                    and not EmulationControllerCommandIds.Left and not EmulationControllerCommandIds.Right).ToArray();
        if (type is not PeripheralCategory.SegaSaturnThreeDControlPad and not PeripheralCategory.SegaDreamcastController and not PeripheralCategory.SegaPaddleControl
            and not PeripheralCategory.SegaSaturnMissionStick and not PeripheralCategory.SegaSaturnArcadeRacer and not PeripheralCategory.SegaXe1Ap and not PeripheralCategory.SegaSportsPad
            and not PeripheralCategory.SegaDreamcastFishingController and not PeripheralCategory.SegaDreamcastMaracas and not PeripheralCategory.SegaDreamcastTwinStick
            and not PeripheralCategory.SegaDreamcastLightGun)
            return definitions;
        var horizontal = new[]
        {
            new InputBindingDefinition(EmulationControllerCommandIds.LeftStickLeft, string.Empty, string.Empty, "X−") { OppositeDirectionId = EmulationControllerCommandIds.LeftStickRight },
            new InputBindingDefinition(EmulationControllerCommandIds.LeftStickRight, string.Empty, string.Empty, "X+") { OppositeDirectionId = EmulationControllerCommandIds.LeftStickLeft }
        };
        if (type is PeripheralCategory.SegaPaddleControl or PeripheralCategory.SegaSaturnArcadeRacer) return definitions.Concat(horizontal).ToArray();
        var axes = definitions.Concat(horizontal).Concat(new[]
        {
            new InputBindingDefinition(EmulationControllerCommandIds.LeftStickUp, string.Empty, string.Empty, "Y−") { OppositeDirectionId = EmulationControllerCommandIds.LeftStickDown },
            new InputBindingDefinition(EmulationControllerCommandIds.LeftStickDown, string.Empty, string.Empty, "Y+") { OppositeDirectionId = EmulationControllerCommandIds.LeftStickUp }
        }).ToArray();
        if (type == PeripheralCategory.SegaDreamcastFishingController)
            axes = axes.Concat(new[]
            {
                new InputBindingDefinition(SegaInputCommandIds.FishingZNegative, string.Empty, string.Empty, SegaInputCommandIds.ZMinusLabel) { OppositeDirectionId = SegaInputCommandIds.FishingZPositive },
                new InputBindingDefinition(SegaInputCommandIds.FishingZPositive, string.Empty, string.Empty, SegaInputCommandIds.ZPlusLabel) { OppositeDirectionId = SegaInputCommandIds.FishingZNegative }
            }).ToArray();
        if (type is not PeripheralCategory.SegaSaturnMissionStick and not PeripheralCategory.SegaXe1Ap
            and not PeripheralCategory.SegaDreamcastFishingController and not PeripheralCategory.SegaDreamcastMaracas and not PeripheralCategory.SegaDreamcastTwinStick) return axes;
        return axes.Concat(new[]
        {
            new InputBindingDefinition(EmulationControllerCommandIds.RightStickUp, string.Empty, string.Empty, "RY−") { OppositeDirectionId = EmulationControllerCommandIds.RightStickDown },
            new InputBindingDefinition(EmulationControllerCommandIds.RightStickDown, string.Empty, string.Empty, "RY+") { OppositeDirectionId = EmulationControllerCommandIds.RightStickUp }
        }).Concat(type is PeripheralCategory.SegaXe1Ap or PeripheralCategory.SegaDreamcastFishingController or PeripheralCategory.SegaDreamcastMaracas or PeripheralCategory.SegaDreamcastTwinStick ? new[]
        {
            new InputBindingDefinition(EmulationControllerCommandIds.RightStickLeft, string.Empty, string.Empty, "RX−") { OppositeDirectionId = EmulationControllerCommandIds.RightStickRight },
            new InputBindingDefinition(EmulationControllerCommandIds.RightStickRight, string.Empty, string.Empty, "RX+") { OppositeDirectionId = EmulationControllerCommandIds.RightStickLeft }
        } : Array.Empty<InputBindingDefinition>()).ToArray();
    }

    private static IReadOnlyList<InputBindingDefinition> DigitalControllerDefinitions(PeripheralCategory type) =>
        type switch
        {
            PeripheralCategory.None => [],
            PeripheralCategory.SegaMasterSystemController or PeripheralCategory.SegaControlStick =>
            [
                Definition(InputSettingsFunctionsConstants.Up, InputSettingsFunctionsConstants.ResourceControllerActionUp, string.Empty),
                Definition(InputSettingsFunctionsConstants.Down, InputSettingsFunctionsConstants.ResourceControllerActionDown, string.Empty),
                Definition(InputSettingsFunctionsConstants.Left, InputSettingsFunctionsConstants.ResourceControllerActionLeft, string.Empty),
                Definition(InputSettingsFunctionsConstants.Right, InputSettingsFunctionsConstants.ResourceControllerActionRight, string.Empty),
                Definition(InputSettingsFunctionsConstants.B, InputSettingsFunctionsConstants.ButtonOne, string.Empty),
                Definition(InputSettingsFunctionsConstants.A, InputSettingsFunctionsConstants.ButtonTwo, string.Empty)
            ],
            PeripheralCategory.SegaGameGearController =>
            [
                Definition(InputSettingsFunctionsConstants.Up, InputSettingsFunctionsConstants.ResourceControllerActionUp, string.Empty),
                Definition(InputSettingsFunctionsConstants.Down, InputSettingsFunctionsConstants.ResourceControllerActionDown, string.Empty),
                Definition(InputSettingsFunctionsConstants.Left, InputSettingsFunctionsConstants.ResourceControllerActionLeft, string.Empty),
                Definition(InputSettingsFunctionsConstants.Right, InputSettingsFunctionsConstants.ResourceControllerActionRight, string.Empty),
                Definition(InputSettingsFunctionsConstants.B, InputSettingsFunctionsConstants.ButtonOne, string.Empty),
                Definition(InputSettingsFunctionsConstants.A, InputSettingsFunctionsConstants.ButtonTwo, string.Empty),
                Definition(InputSettingsFunctionsConstants.Start, InputSettingsFunctionsConstants.ButtonStart, string.Empty)
            ],
            PeripheralCategory.SegaMegaDriveThreeButton or PeripheralCategory.SegaMegaDriveSixButton
                or PeripheralCategory.SegaArcadePowerStick or PeripheralCategory.SegaArcadePowerStickSixButton =>
                MegaDriveDefinitions(type is PeripheralCategory.SegaMegaDriveSixButton or PeripheralCategory.SegaArcadePowerStickSixButton),
            PeripheralCategory.SegaXe1Ap =>
            [
                Definition(EmulationControllerCommandIds.R, string.Empty, string.Empty, "A"),
                Definition(EmulationControllerCommandIds.R2, string.Empty, string.Empty, "B"),
                Definition(EmulationControllerCommandIds.L, string.Empty, string.Empty, "C"),
                Definition(EmulationControllerCommandIds.L2, string.Empty, string.Empty, "D"),
                Definition(EmulationControllerCommandIds.Y, string.Empty, string.Empty, "E1"),
                Definition(EmulationControllerCommandIds.B, string.Empty, string.Empty, "E2"),
                Definition(EmulationControllerCommandIds.Select, string.Empty, string.Empty, "SELECT"),
                Definition(EmulationControllerCommandIds.Start, string.Empty, string.Empty, "START")
            ],
            PeripheralCategory.SegaSaturnTwinStick =>
            [
                Definition(EmulationControllerCommandIds.Up, string.Empty, string.Empty, "L ↑"),
                Definition(EmulationControllerCommandIds.Right, string.Empty, string.Empty, "L →"),
                Definition(EmulationControllerCommandIds.Down, string.Empty, string.Empty, "L ↓"),
                Definition(EmulationControllerCommandIds.Left, string.Empty, string.Empty, "L ←"),
                Definition(EmulationControllerCommandIds.R2, string.Empty, string.Empty, "L"),
                Definition(EmulationControllerCommandIds.L2, InputSettingsFunctionsConstants.TriggerLeft, string.Empty),
                Definition(EmulationControllerCommandIds.Start, InputSettingsFunctionsConstants.ButtonStart, string.Empty),
                Definition(EmulationControllerCommandIds.B, InputSettingsFunctionsConstants.TriggerRight, string.Empty),
                Definition(EmulationControllerCommandIds.A, string.Empty, string.Empty, "R ↓"),
                Definition(EmulationControllerCommandIds.R, string.Empty, string.Empty, "R"),
                Definition(EmulationControllerCommandIds.Y, string.Empty, string.Empty, "R ←"),
                Definition(EmulationControllerCommandIds.X, string.Empty, string.Empty, "R ↑"),
                Definition(EmulationControllerCommandIds.L, string.Empty, string.Empty, "R →")
            ],
            PeripheralCategory.SegaSaturnController or PeripheralCategory.SegaSaturnThreeDControlPad
                or PeripheralCategory.SegaSaturnVirtuaStick =>
            [
                Definition(InputSettingsFunctionsConstants.Up, InputSettingsFunctionsConstants.ResourceControllerActionUp, string.Empty),
                Definition(InputSettingsFunctionsConstants.Down, InputSettingsFunctionsConstants.ResourceControllerActionDown, string.Empty),
                Definition(InputSettingsFunctionsConstants.Left, InputSettingsFunctionsConstants.ResourceControllerActionLeft, string.Empty),
                Definition(InputSettingsFunctionsConstants.Right, InputSettingsFunctionsConstants.ResourceControllerActionRight, string.Empty),
                Definition(InputSettingsFunctionsConstants.B, InputSettingsFunctionsConstants.ButtonA, string.Empty),
                Definition(InputSettingsFunctionsConstants.A, InputSettingsFunctionsConstants.ButtonB, string.Empty),
                Definition(InputSettingsFunctionsConstants.R, InputSettingsFunctionsConstants.ButtonC, string.Empty),
                Definition(InputSettingsFunctionsConstants.Y, InputSettingsFunctionsConstants.ButtonX, string.Empty),
                Definition(InputSettingsFunctionsConstants.X, InputSettingsFunctionsConstants.ButtonY, string.Empty),
                Definition(InputSettingsFunctionsConstants.L, InputSettingsFunctionsConstants.ButtonZ, string.Empty),
                Definition(InputSettingsFunctionsConstants.Start, InputSettingsFunctionsConstants.ButtonStart, string.Empty),
                Definition(InputSettingsFunctionsConstants.L2, InputSettingsFunctionsConstants.TriggerLeft, string.Empty),
                Definition(InputSettingsFunctionsConstants.R2, InputSettingsFunctionsConstants.TriggerRight, string.Empty)
            ],
            PeripheralCategory.SegaDreamcastMaracas =>
            [
                Definition(EmulationControllerCommandIds.B, string.Empty, string.Empty, "A"),
                Definition(EmulationControllerCommandIds.A, string.Empty, string.Empty, "B"),
                Definition(EmulationControllerCommandIds.X, string.Empty, string.Empty, "C"),
                Definition(EmulationControllerCommandIds.L, string.Empty, string.Empty, "D"),
                Definition(EmulationControllerCommandIds.R, string.Empty, string.Empty, "Z"),
                Definition(EmulationControllerCommandIds.Start, string.Empty, string.Empty, "START")
            ],
            PeripheralCategory.SegaDreamcastLightGun =>
            [
                Definition(InputSettingsFunctionsConstants.Up, InputSettingsFunctionsConstants.ResourceControllerActionUp, string.Empty),
                Definition(InputSettingsFunctionsConstants.Down, InputSettingsFunctionsConstants.ResourceControllerActionDown, string.Empty),
                Definition(InputSettingsFunctionsConstants.Left, InputSettingsFunctionsConstants.ResourceControllerActionLeft, string.Empty),
                Definition(InputSettingsFunctionsConstants.Right, InputSettingsFunctionsConstants.ResourceControllerActionRight, string.Empty),
                Definition(InputSettingsFunctionsConstants.B, InputSettingsFunctionsConstants.ResourceControllerActionFire1, InputSettingsFunctionsConstants.MouseLeft),
                Definition(InputSettingsFunctionsConstants.A, InputSettingsFunctionsConstants.ResourceControllerActionFire2, string.Empty),
                Definition(InputSettingsFunctionsConstants.Start, InputSettingsFunctionsConstants.ButtonStart, string.Empty),
                Definition(InputSettingsFunctionsConstants.Select, InputSettingsFunctionsConstants.ResourceControllerActionReload, InputSettingsFunctionsConstants.MouseRight)
            ],
            PeripheralCategory.SegaDreamcastTwinStick =>
            [
                Definition(InputSettingsFunctionsConstants.B, InputSettingsFunctionsConstants.ButtonA, string.Empty),
                Definition(InputSettingsFunctionsConstants.A, InputSettingsFunctionsConstants.ButtonB, string.Empty),
                Definition(InputSettingsFunctionsConstants.Y, InputSettingsFunctionsConstants.ButtonX, string.Empty),
                Definition(InputSettingsFunctionsConstants.X, InputSettingsFunctionsConstants.ButtonY, string.Empty),
                Definition(InputSettingsFunctionsConstants.Select, string.Empty, string.Empty, SegaInputCommandIds.ButtonD),
                Definition(InputSettingsFunctionsConstants.Start, InputSettingsFunctionsConstants.ButtonStart, string.Empty)
            ],
            PeripheralCategory.SegaDreamcastArcadeStick =>
            [
                Definition(InputSettingsFunctionsConstants.Up, InputSettingsFunctionsConstants.ResourceControllerActionUp, string.Empty),
                Definition(InputSettingsFunctionsConstants.Down, InputSettingsFunctionsConstants.ResourceControllerActionDown, string.Empty),
                Definition(InputSettingsFunctionsConstants.Left, InputSettingsFunctionsConstants.ResourceControllerActionLeft, string.Empty),
                Definition(InputSettingsFunctionsConstants.Right, InputSettingsFunctionsConstants.ResourceControllerActionRight, string.Empty),
                Definition(InputSettingsFunctionsConstants.B, InputSettingsFunctionsConstants.ButtonA, string.Empty),
                Definition(InputSettingsFunctionsConstants.A, InputSettingsFunctionsConstants.ButtonB, string.Empty),
                Definition(InputSettingsFunctionsConstants.L, string.Empty, string.Empty, SegaInputCommandIds.ButtonC),
                Definition(InputSettingsFunctionsConstants.Y, InputSettingsFunctionsConstants.ButtonX, string.Empty),
                Definition(InputSettingsFunctionsConstants.X, InputSettingsFunctionsConstants.ButtonY, string.Empty),
                Definition(InputSettingsFunctionsConstants.R, string.Empty, string.Empty, SegaInputCommandIds.ButtonZ),
                Definition(InputSettingsFunctionsConstants.Start, InputSettingsFunctionsConstants.ButtonStart, string.Empty)
            ],
            PeripheralCategory.SegaDreamcastController =>
            [
                Definition(InputSettingsFunctionsConstants.Up, InputSettingsFunctionsConstants.ResourceControllerActionUp, string.Empty),
                Definition(InputSettingsFunctionsConstants.Down, InputSettingsFunctionsConstants.ResourceControllerActionDown, string.Empty),
                Definition(InputSettingsFunctionsConstants.Left, InputSettingsFunctionsConstants.ResourceControllerActionLeft, string.Empty),
                Definition(InputSettingsFunctionsConstants.Right, InputSettingsFunctionsConstants.ResourceControllerActionRight, string.Empty),
                Definition(InputSettingsFunctionsConstants.B, InputSettingsFunctionsConstants.ButtonA, string.Empty),
                Definition(InputSettingsFunctionsConstants.A, InputSettingsFunctionsConstants.ButtonB, string.Empty),
                Definition(InputSettingsFunctionsConstants.Y, InputSettingsFunctionsConstants.ButtonX, string.Empty),
                Definition(InputSettingsFunctionsConstants.X, InputSettingsFunctionsConstants.ButtonY, string.Empty),
                Definition(InputSettingsFunctionsConstants.Start, InputSettingsFunctionsConstants.ButtonStart, string.Empty),
                Definition(InputSettingsFunctionsConstants.L2, InputSettingsFunctionsConstants.TriggerLeft, string.Empty),
                Definition(InputSettingsFunctionsConstants.R2, InputSettingsFunctionsConstants.TriggerRight, string.Empty)
            ],
            _ =>
            [
            Definition(InputSettingsFunctionsConstants.Up, InputSettingsFunctionsConstants.ResourceControllerActionUp, string.Empty),
            Definition(InputSettingsFunctionsConstants.Down, InputSettingsFunctionsConstants.ResourceControllerActionDown, string.Empty),
            Definition(InputSettingsFunctionsConstants.Left, InputSettingsFunctionsConstants.ResourceControllerActionLeft, string.Empty),
            Definition(InputSettingsFunctionsConstants.Right, InputSettingsFunctionsConstants.ResourceControllerActionRight, string.Empty),
            Definition(InputSettingsFunctionsConstants.B, InputSettingsFunctionsConstants.ResourceControllerActionFire1, string.Empty),
            Definition(InputSettingsFunctionsConstants.A, InputSettingsFunctionsConstants.ResourceControllerActionFire2, string.Empty)
            ]
        };

    private static IReadOnlyList<InputBindingDefinition> MegaDriveDefinitions(bool sixButton)
    {
        var definitions = new List<InputBindingDefinition>
        {
            Definition(InputSettingsFunctionsConstants.Up, InputSettingsFunctionsConstants.ResourceControllerActionUp, string.Empty),
            Definition(InputSettingsFunctionsConstants.Down, InputSettingsFunctionsConstants.ResourceControllerActionDown, string.Empty),
            Definition(InputSettingsFunctionsConstants.Left, InputSettingsFunctionsConstants.ResourceControllerActionLeft, string.Empty),
            Definition(InputSettingsFunctionsConstants.Right, InputSettingsFunctionsConstants.ResourceControllerActionRight, string.Empty),
            Definition(InputSettingsFunctionsConstants.Y, InputSettingsFunctionsConstants.ButtonA, string.Empty),
            Definition(InputSettingsFunctionsConstants.B, InputSettingsFunctionsConstants.ButtonB, string.Empty),
            Definition(InputSettingsFunctionsConstants.A, InputSettingsFunctionsConstants.ButtonC, string.Empty),
            Definition(InputSettingsFunctionsConstants.Start, InputSettingsFunctionsConstants.ButtonStart, string.Empty)
        };
        if (sixButton)
        {
            definitions.Add(Definition(InputSettingsFunctionsConstants.L, InputSettingsFunctionsConstants.ButtonX, string.Empty));
            definitions.Add(Definition(InputSettingsFunctionsConstants.X, InputSettingsFunctionsConstants.ButtonY, string.Empty));
            definitions.Add(Definition(InputSettingsFunctionsConstants.R, InputSettingsFunctionsConstants.ButtonZ, string.Empty));
            definitions.Add(Definition(InputSettingsFunctionsConstants.Select, InputSettingsFunctionsConstants.ButtonMode, string.Empty));
        }
        return definitions;
    }

    private static InputBindingDefinition Definition(string id, string resourceKey, string defaultBinding, string? invariant = null) => new(id, resourceKey, defaultBinding, EmulationSdk.InputProcessing.BindingDisplayValue(resourceKey, invariant));

    private static EmulationControllerChoice Choice(PeripheralCategory type) => new(
        type.ToString(), ControllerResourceKey(type), InvariantDisplayValue: SegaSpecializedInputCommands.OfficialName(type), BindingDefinitions: ControllerDefinitions(type),
        CompatibleVisualIds: CompatibleVisualIds(type), DefaultVisualId: DefaultVisualId(type),
        VisualCommandIds: VisualCommandIds(type))
    {
        EmulatedPeripherals = EmulatedPeripheralCatalog.All,
        PeripheralControlBindings = BuildPeripheralControlBindings(type),
        Category = type switch
        {
            PeripheralCategory.None => PeripheralHardwareCategory.None,
            PeripheralCategory.Automatic => PeripheralHardwareCategory.Unspecified,
            PeripheralCategory.SegaDreamcastKeyboard => PeripheralHardwareCategory.Keyboard,
            PeripheralCategory.SegaDreamcastMouse => PeripheralHardwareCategory.Mouse,
            PeripheralCategory.SegaSg1000Joystick or PeripheralCategory.SegaControlStick or PeripheralCategory.SegaArcadePowerStick
                or PeripheralCategory.SegaArcadePowerStickSixButton or PeripheralCategory.SegaSaturnTwinStick or PeripheralCategory.SegaSaturnVirtuaStick
                or PeripheralCategory.SegaDreamcastArcadeStick or PeripheralCategory.SegaDreamcastTwinStick or PeripheralCategory.SegaPaddleControl => PeripheralHardwareCategory.Joystick,
            PeripheralCategory.SegaXe1Ap or PeripheralCategory.SegaSaturnMissionStick => PeripheralHardwareCategory.FlightSimulation,
            PeripheralCategory.SegaHandleController or PeripheralCategory.SegaSaturnArcadeRacer => PeripheralHardwareCategory.RacingSimulation,
            PeripheralCategory.SegaLightPhaser or PeripheralCategory.SegaMegaMouse or PeripheralCategory.SegaMenacer or PeripheralCategory.SegaSportsPad
                or PeripheralCategory.SegaSaturnVirtuaGun or PeripheralCategory.SegaSaturnShuttleMouse
                or PeripheralCategory.SegaDreamcastLightGun => PeripheralHardwareCategory.PointingDevice,
            PeripheralCategory.SegaSc3000Keyboard or PeripheralCategory.SegaActivator
                or PeripheralCategory.SegaDreamcastFishingController or PeripheralCategory.SegaDreamcastMaracas or PeripheralCategory.SegaDreamcastTwinStick => PeripheralHardwareCategory.OtherSimulation,
            _ => PeripheralHardwareCategory.Gamepad
        }
    };

    /// <summary>Décrit les touches du clavier principal selon les règles matérielles déjà utilisées.</summary>
    /// <param name="configuration">Profil et associations empruntés à consulter.</param>
    /// <returns>Définitions de clavier du profil ; liste vide sans clavier pris en charge.</returns>
    internal static IReadOnlyList<InputBindingDefinition> KeyboardDefinitions(MachineConfiguration configuration)
    {
        var definitions = ExplicitKeyboardDefinitions(configuration);
        return configuration.Model is ModelConstants.Sc3000 or ModelConstants.Sf7000
            && configuration.EmulatorId == Emulators.SegaEmu.Constants.CoreConstants.Id
            ? definitions.Concat((configuration.Model == ModelConstants.Sf7000
                ? Emulators.SegaEmu.Machines.Sf7000.Services.Sf7000Machine.SupportedKeys
                : Emulators.SegaEmu.Machines.Sc3000.Sc3000Machine.SupportedKeys)
                .Where(key => !definitions.Any(item => item.Id == key.ToString()))
                .Select(key => ComputerKey(key, key.ToString(), InputSnapshotFunctionsConstants.Keyboard + key))).ToArray()
            : definitions;
    }

    private static IReadOnlyList<InputBindingDefinition> ExplicitKeyboardDefinitions(MachineConfiguration configuration) =>
        configuration.Model == ModelConstants.Dreamcast && configuration.EmulatorId == Emulators.SegaEmu.Constants.CoreConstants.Id
            ? Enum.GetValues<EmulationKey>().Where(key => key != EmulationKey.Unknown)
                .Select(key => ComputerKey(key, key.ToString(), InputSnapshotFunctionsConstants.Keyboard + key)).ToArray()
            : configuration.Model is ModelConstants.Sc3000 or ModelConstants.Sf7000 &&
        configuration.EmulatorId == Emulators.SegaEmu.Constants.CoreConstants.Id
            ?
            [
                ComputerKey(EmulationKey.Escape, "ENG / DIER’S"),
                ComputerKey(EmulationKey.Insert, "HOME CLR"),
                ComputerKey(EmulationKey.Delete, "INST DEL"),
                ComputerKey(EmulationKey.Return, "RETURN"),
                ComputerKey(EmulationKey.F1, "FUNC"),
                ComputerKey(EmulationKey.Break, "BREAK"),
                ComputerKey(EmulationKey.LeftAlt, "GRAPH"),
                ComputerKey(EmulationKey.LeftControl, "CTRL"),
                ComputerKey(EmulationKey.LeftShift, "SHIFT"),
                ComputerKey(EmulationKey.Up, "↑"),
                ComputerKey(EmulationKey.Down, "↓"),
                ComputerKey(EmulationKey.Left, "←"),
                ComputerKey(EmulationKey.Right, "→"),
                ComputerKey(EmulationKey.Backquote, "π"),
                ComputerKey(EmulationKey.SegaSc3000Caret, "^", string.Empty),
                ComputerKey(EmulationKey.Backslash, "¥"),
                ComputerKey(EmulationKey.SegaSc3000Reset, "RESET", string.Empty)
            ]
            : [];
}
