using RetroMediaLab.Emulation;
namespace RetroMediaLab.Emulation.Sega.Common.Machines.Common.Functions;

internal static class InputSnapshotFunctions
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MachineConfiguration, InputConfiguration> Projections = new();
    internal static InputConfiguration ProjectPlayers(MachineConfiguration configuration)
        => Projections.GetValue(configuration, BuildPlayers);

    private static InputConfiguration BuildPlayers(MachineConfiguration configuration)
    {
        var input = configuration.Input ?? new InputConfiguration();
        if (!SegaInputTopology.JCartEnabled(configuration) && !Enumerable.Range(0, ModelCatalog.Get(configuration.Model).ControllerPortCount)
            .Any(port => SegaInputTopology.Root(configuration, port) == PeripheralCategory.None
                || SegaInputTopology.Root(configuration, port) == PeripheralCategory.SegaJustifier
                || SegaInputTopology.IsAdapter(SegaInputTopology.Root(configuration, port)))) return input;
        var players = SegaInputTopology.Players(configuration);
        return input with { Controllers = players.Select((player, index) =>
            (input.Controllers?.FirstOrDefault(binding => binding.Port == player.Index)
                ?? new ControllerBinding(player.Index, player.Peripheral)) with { Port = index, Peripheral = player.Peripheral }).ToArray() };
    }

    private static EmulationControllerControls MapDeviceControls(PeripheralCategory type,
        IReadOnlyDictionary<string, string>? mappings, EmulationControllerState source,
        IReadOnlyList<EmulationControllerState> physical, IReadOnlySet<EmulationKey> keys,
        IReadOnlyDictionary<string, bool> mouse, int deadZone = 0)
    {
        if (type == PeripheralCategory.SegaDreamcastFishingController && mappings is not null
            && (mappings.ContainsKey(SegaInputCommandIds.FishingZNegative) || mappings.ContainsKey(SegaInputCommandIds.FishingZPositive)))
        {
            short z = EmulationSdk.InputProcessing.MapControllerAxis(mappings,
                SegaInputCommandIds.FishingZPositive, SegaInputCommandIds.FishingZNegative,
                source, physical, keys, mouse, deadZone);
            if (z == 0) return EmulationControllerControls.Empty;
            var fishingControls = new Dictionary<string, float>()
            {
                [SegaInputCommandIds.FishingZ] = z >= 0 ? z / (float)short.MaxValue : z / -(float)short.MinValue
            };
            return new(fishingControls);
        }
        var definitions = SegaSpecializedInputCommands.Definitions(type);
        if (definitions is null) return EmulationControllerControls.Empty;
        if (SegaInputTopology.IsAdapter(type)) return EmulationControllerControls.Empty;
        if (mappings is null || mappings.Count == 0) return EmulationControllerControls.Empty;
        var values = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        foreach (var definition in definitions)
        {
            string? expression = mappings?.GetValueOrDefault(definition.Id) ?? definition.DefaultBinding;
            if (string.IsNullOrWhiteSpace(expression)) continue;
            var controller = EmulationSdk.InputProcessing.ResolveSourceController(expression, physical, source);
            float value = EmulationSdk.InputProcessing.InputSourcePressure(expression, controller, physical, keys, mouse);
            values[definition.Id] = deadZone > 0 && expression.StartsWith(InputSnapshotFunctionsConstants.Controller, StringComparison.OrdinalIgnoreCase)
                ? EmulationSdk.InputProcessing.ApplyDeadZone(value, deadZone) : value;
        }
        if (SegaSpecializedInputCommands.Prefix(type) is { } prefix && mappings is not null)
        {
            void Axis(string negative, string positive, string axis)
            {
                if (!mappings.ContainsKey(prefix + negative) && !mappings.ContainsKey(prefix + positive)) return;
                short value = EmulationSdk.InputProcessing.MapControllerAxis(mappings,
                    prefix + positive, prefix + negative, source, physical, keys, mouse, deadZone);
                values[prefix + axis] = value >= 0 ? value / (float)short.MaxValue : value / -(float)short.MinValue;
            }
            Axis(SegaInputCommandIds.XNegative, SegaInputCommandIds.XPositive, SegaInputCommandIds.AxisX);
            Axis(SegaInputCommandIds.YNegative, SegaInputCommandIds.YPositive, SegaInputCommandIds.AxisY);
            Axis(SegaInputCommandIds.ZNegative, SegaInputCommandIds.ZPositive, SegaInputCommandIds.AxisZ);
        }
        return values.Count == 0 ? EmulationControllerControls.Empty : new(values);
    }
    /// <summary>Projette les entrées de session par le contrat Common et applique la bascule du pointeur.</summary>
    /// <param name="snapshot">Instantané physique emprunté, dont les collections restent inchangées.</param>
    /// <param name="configuration">Configuration complète et courante : modèle, cœur, options et associations.</param>
    /// <param name="mapper">Adaptateur emprunté chargé de traduire les commandes ; null utilise la projection de repli du module.</param>
    /// <param name="controllerPointerSwitchPressed">Impulsion de session ajoutant Contrôle droit aux touches projetées.</param>
    /// <returns>Instantané adapté au cœur ; sans impulsion, le résultat du projecteur est conservé tel quel.</returns>
    /// <remarks>La bascule est appliquée après la projection, comme pour les cœurs qui la prennent déjà en charge.
    /// Elle copie l'ensemble des touches avant ajout, conserve les autres entrées et ne modifie ni la source
    /// ni la configuration. Cette opération ne crée aucun cœur et ne possède aucune ressource native.</remarks>
    internal static EmulationInputSnapshot Apply(EmulationInputSnapshot snapshot, MachineConfiguration configuration, IEmulatorInputMapper? mapper = null, bool controllerPointerSwitchPressed = false, SegaInputProjection? projection = null)
    {
        if (configuration.EmulatorId == Emulators.SegaEmu.Constants.CoreConstants.Id)
        {
            var result = (projection ?? new SegaInputProjection()).MapInput(snapshot, configuration);
            return controllerPointerSwitchPressed ? result with { Keys = new HashSet<EmulationKey>(result.Keys) { EmulationKey.RightControl } } : result;
        }
        var projected = mapper is null && SegaInputTopology.Applies(configuration) ? ProjectPlayers(configuration) : configuration.Input;
        var mapped = mapper?.MapInput(snapshot, configuration) ?? InputSnapshotFunctions.Apply(snapshot, projected, false,
            InputSettingsFunctions.SupportsTerebiStylus(configuration));
        if (configuration.Model == ModelConstants.Dreamcast &&
            configuration.EmulatorId == Emulators.SegaEmu.Constants.CoreConstants.Id)
            mapped = mapped with { Keys = snapshot.Keys };
        return controllerPointerSwitchPressed ? mapped with { Keys = new HashSet<EmulationKey>(mapped.Keys) { EmulationKey.RightControl } } : mapped;
    }


    internal static EmulationInputSnapshot Apply(EmulationInputSnapshot snapshot, InputConfiguration? configuration, bool controllerPointerSwitchPressed,
        bool mapTerebiStylus = false)
    {
        configuration ??= new InputConfiguration();
        var hostKeys = snapshot.Keys;
        var physicalMouse = EmulationSdk.InputProcessing.PhysicalMouse(snapshot);
        var pointer = MapPointer(snapshot.Pointer, snapshot.Controllers, hostKeys, physicalMouse, configuration.MouseButtonMappings);
        if (mapTerebiStylus)
        {
            string binding = configuration.TerebiStylusBinding ?? string.Empty;
            var fallback = snapshot.Controllers.FirstOrDefault() ?? EmulationControllerState.Empty;
            pointer = pointer with { Left = IsSourcePressed(binding,
                ControllerForSource(binding, snapshot.Controllers, fallback), hostKeys, physicalMouse) };
        }
        var mappedKeys = EmulationSdk.InputProcessing.MapKeyboard(snapshot, configuration.KeyboardBindings ?? configuration.KeyboardMappings?.ToDictionary(item => item.Key, item => item.Value.ToString(), StringComparer.Ordinal));
        if (controllerPointerSwitchPressed)
            mappedKeys = new HashSet<EmulationKey>(mappedKeys) { EmulationKey.RightControl };
        var controllers = MapControllers(snapshot.Controllers, hostKeys, physicalMouse, configuration.Controllers);
        if (mapTerebiStylus && configuration.MouseBindings is { Count: > 0 })
        {
            var source = snapshot.Controllers.FirstOrDefault() ?? EmulationControllerState.Empty;
            var controls = MapDeviceControls(PeripheralCategory.SegaTerebiOekaki, configuration.MouseBindings,
                source, snapshot.Controllers, hostKeys, physicalMouse);
            controllers[0] = controllers[0] with { Controls = new EmulationControllerControls(controls.Append(
                new KeyValuePair<string, float>(SegaInputCommandIds.Terebi + SegaInputCommandIds.Pen, pointer.Left ? 1f : 0f))) };
        }
        return snapshot with
        {
            Keys = mappedKeys,
            Pointer = pointer,
            Controllers = controllers
        };
    }

    private static EmulationPointerState MapPointer(EmulationPointerState pointer,
        IReadOnlyList<EmulationControllerState> controllers, IReadOnlySet<EmulationKey> keys,
        IReadOnlyDictionary<string, bool> physicalMouse,
        IReadOnlyDictionary<string, MouseAction>? mappings)
    {
        mappings ??= InputSnapshotDictionary.DefaultMouseMappings;
        var fallbackController = controllers.FirstOrDefault() ?? EmulationControllerState.Empty;
        return pointer with
        {
            Left = IsMouseActionPressed(MouseAction.LeftButton, mappings, controllers, keys, physicalMouse, fallbackController),
            Right = IsMouseActionPressed(MouseAction.RightButton, mappings, controllers, keys, physicalMouse, fallbackController),
            Middle = IsMouseActionPressed(MouseAction.MiddleButton, mappings, controllers, keys, physicalMouse, fallbackController)
        };
    }

    private static bool IsMouseActionPressed(MouseAction action,
        IReadOnlyDictionary<string, MouseAction> mappings,
        IReadOnlyList<EmulationControllerState> controllers, IReadOnlySet<EmulationKey> keys,
        IReadOnlyDictionary<string, bool> physicalMouse,
        EmulationControllerState fallbackController) => mappings.Any(mapping => mapping.Value == action && IsSourcePressed(mapping.Key, ControllerForSource(mapping.Key, controllers, fallbackController), keys, physicalMouse));

    private static EmulationControllerState[] MapControllers(
        IReadOnlyList<EmulationControllerState> physical, IReadOnlySet<EmulationKey> keys,
        IReadOnlyDictionary<string, bool> physicalMouse,
        IReadOnlyList<ControllerBinding>? bindings)
    {
        int count = bindings?.Count > 0 ? Math.Max(4, bindings.Max(item => item.Port) + 1) : 4;
        var result = new EmulationControllerState[count];
        for (var port = 0; port < result.Length; port++)
        {
            var binding = bindings?.FirstOrDefault(item => item.Port == port);
            if (binding is { DeadZonePercent: < 0 or > 100 }) throw new ArgumentOutOfRangeException(nameof(bindings), nameof(ControllerBinding.DeadZonePercent));
            var source = EmulationSdk.InputProcessing.ResolveController(binding?.DeviceId, physical, port);
            if (binding?.Mappings is not { Count: > 0 }
                || !binding.Mappings.Any(mapping => !string.IsNullOrWhiteSpace(mapping.Key) && !string.IsNullOrWhiteSpace(mapping.Value)))
            {
                result[port] = binding is not null && SegaSpecializedInputCommands.Definitions(binding.Peripheral) is not null
                    ? EmulationControllerState.Empty with { Controls = MapDeviceControls(binding.Peripheral, binding.Mappings, source, physical, keys, physicalMouse, binding.DeadZonePercent) }
                    : EmulationControllerState.Empty;
                continue;
            }
            uint buttons = 0;
            foreach (var mapping in binding.Mappings)
            {
                var targetInKey = InputSnapshotDictionary.ButtonIndexes.TryGetValue(mapping.Key, out var keyTarget);
                var target = targetInKey ? keyTarget : InputSnapshotDictionary.ButtonIndexes.GetValueOrDefault(mapping.Value, -1);
                var sourceName = targetInKey ? mapping.Value : mapping.Key;
                var mappingSource = EmulationSdk.InputProcessing.ResolveSourceController(sourceName, physical, source);
                if (target >= 0 && IsSourcePressed(sourceName, mappingSource, keys, physicalMouse))
                    buttons |= 1u << target;
            }
            var analog = binding.Peripheral is PeripheralCategory.SegaSaturnThreeDControlPad or PeripheralCategory.SegaDreamcastController or PeripheralCategory.SegaPaddleControl
                or PeripheralCategory.SegaSaturnMissionStick or PeripheralCategory.SegaSaturnArcadeRacer or PeripheralCategory.SegaXe1Ap or PeripheralCategory.SegaSportsPad
                or PeripheralCategory.SegaDreamcastFishingController or PeripheralCategory.SegaDreamcastMaracas or PeripheralCategory.SegaDreamcastTwinStick
                or PeripheralCategory.SegaDreamcastLightGun;
            var vertical = analog && binding.Peripheral is not PeripheralCategory.SegaPaddleControl and not PeripheralCategory.SegaSaturnArcadeRacer;
            var throttle = binding.Peripheral is PeripheralCategory.SegaSaturnMissionStick or PeripheralCategory.SegaXe1Ap
                or PeripheralCategory.SegaDreamcastFishingController or PeripheralCategory.SegaDreamcastMaracas or PeripheralCategory.SegaDreamcastTwinStick;
            result[port] = EmulationSdk.InputProcessing.ApplyDeadZones(source, binding.DeadZonePercent) with
            {
                Buttons = buttons,
                Controls = MapDeviceControls(binding.Peripheral, binding.Mappings, source, physical, keys, physicalMouse, binding.DeadZonePercent),
                LeftTrigger = EmulationSdk.InputProcessing.MapControllerPressure(binding.Mappings, EmulationControllerCommandIds.L2, source, physical, keys, physicalMouse, binding.DeadZonePercent),
                RightTrigger = EmulationSdk.InputProcessing.MapControllerPressure(binding.Mappings, EmulationControllerCommandIds.R2, source, physical, keys, physicalMouse, binding.DeadZonePercent),
                LeftX = analog ? EmulationSdk.InputProcessing.MapControllerAxis(binding.Mappings, EmulationControllerCommandIds.LeftStickRight, EmulationControllerCommandIds.LeftStickLeft, source, physical, keys, physicalMouse, binding.DeadZonePercent) : (short)0,
                LeftY = vertical ? EmulationSdk.InputProcessing.MapControllerAxis(binding.Mappings, EmulationControllerCommandIds.LeftStickDown, EmulationControllerCommandIds.LeftStickUp, source, physical, keys, physicalMouse, binding.DeadZonePercent) : (short)0,
                RightX = throttle && binding.Peripheral != PeripheralCategory.SegaSaturnMissionStick
                    ? EmulationSdk.InputProcessing.MapControllerAxis(binding.Mappings, EmulationControllerCommandIds.RightStickRight, EmulationControllerCommandIds.RightStickLeft, source, physical, keys, physicalMouse, binding.DeadZonePercent) : (short)0,
                RightY = throttle ? EmulationSdk.InputProcessing.MapControllerAxis(binding.Mappings, EmulationControllerCommandIds.RightStickDown, EmulationControllerCommandIds.RightStickUp, source, physical, keys, physicalMouse, binding.DeadZonePercent) : (short)0
            };
        }
        return result;
    }

    private static IReadOnlyDictionary<string, bool> PhysicalMouse(EmulationPointerState pointer) => EmulationSdk.InputProcessing.PhysicalMouse(pointer);

    private static bool IsSourcePressed(string sourceName, EmulationControllerState controller, IReadOnlySet<EmulationKey> keys, IReadOnlyDictionary<string, bool> mouse)
    {
        if (sourceName.Contains('+' ) && !sourceName.EndsWith('+')) return EmulationSdk.InputProcessing.InputSourcePressure(sourceName, controller, [controller], keys, mouse) > .5f;
        if (TryRemovePrefix(sourceName, InputSnapshotFunctionsConstants.Controller, out var controllerSource))
        {
            var value = EmulationSdk.InputProcessing.ControllerSourceValue(controllerSource, controller);
            return EmulationSdk.InputProcessing.IsControllerSourcePressed(controllerSource, controller, value);
        }
        if (InputSnapshotDictionary.ButtonIndexes.TryGetValue(sourceName, out var legacyIndex))
            return (controller.Buttons & (1u << legacyIndex)) != 0;
        if (TryRemovePrefix(sourceName, InputSnapshotFunctionsConstants.Keyboard, out var keyboardSource)
            && Enum.TryParse<EmulationKey>(keyboardSource, true, out var key))
            return keys.Contains(key);
        return TryRemovePrefix(sourceName, InputSnapshotFunctionsConstants.Mouse, out var mouseSource) && mouse.GetValueOrDefault(mouseSource);
    }

    private static EmulationControllerState ControllerForSource(string source, IReadOnlyList<EmulationControllerState> controllers, EmulationControllerState fallback)
    => EmulationSdk.InputProcessing.ResolveSourceController(source, controllers, fallback, fallbackWhenMissing: true);

    private static bool TryRemovePrefix(string? value, string prefix, out string source)
    => EmulationSdk.InputProcessing.TryRemovePrefix(value, prefix, out source);
}
