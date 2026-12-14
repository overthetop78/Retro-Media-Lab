namespace RetroMediaLab.Emulation.Functions;

internal static class EmulationInputMappingFunctions
{
    /// <summary>Consulte l’unique table de boutons sans exposer ses constantes ni sa collection mutable.</summary>
    internal static int ControllerButtonIndex(string commandId) => ControllerButtons.GetValueOrDefault(commandId, -1);

    /// <summary>Lit les déplacements, les cinq boutons et les deux molettes du pointeur suivant les identifiants natifs communs.</summary>
    /// <remarks>Les déplacements sont bornés sur seize bits signés ; boutons et directions de molette retournent zéro ou un.
    /// La molette horizontale positive correspond à la droite, comme dans les associations de souris ; les requêtes
    /// visant un autre port, un autre index ou un identifiant inconnu restent inactives.</remarks>
    internal static short NativeMouseState(EmulationPointerState pointer, uint port, uint index, uint id)
    {
        if (port != ExternalCoreApiConstants.PrimaryPort || index != ExternalCoreApiConstants.LeftAnalogIndex)
            return ExternalCoreApiConstants.InactiveState;
        return id switch
        {
            ExternalCoreApiConstants.MouseXId => Clamp(pointer.DeltaX),
            ExternalCoreApiConstants.MouseYId => Clamp(pointer.DeltaY),
            ExternalCoreApiConstants.MouseLeftId => Boolean(pointer.Left),
            ExternalCoreApiConstants.MouseRightId => Boolean(pointer.Right),
            ExternalCoreApiConstants.MouseWheelUpId => Boolean(pointer.Wheel > ExternalCoreApiConstants.ConsumedRelativeValue),
            ExternalCoreApiConstants.MouseWheelDownId => Boolean(pointer.Wheel < ExternalCoreApiConstants.ConsumedRelativeValue),
            ExternalCoreApiConstants.MouseMiddleId => Boolean(pointer.Middle),
            ExternalCoreApiConstants.MouseHorizontalWheelUpId => Boolean(pointer.HorizontalWheel > ExternalCoreApiConstants.ConsumedRelativeValue),
            ExternalCoreApiConstants.MouseHorizontalWheelDownId => Boolean(pointer.HorizontalWheel < ExternalCoreApiConstants.ConsumedRelativeValue),
            ExternalCoreApiConstants.MouseButton4Id => Boolean(pointer.ExtendedButton1),
            ExternalCoreApiConstants.MouseButton5Id => Boolean(pointer.ExtendedButton2),
            _ => ExternalCoreApiConstants.InactiveState
        };
    }

    internal static short NativeJoypadState(uint buttons, uint id, uint maximumButtonCount)
    {
        if (id == ExternalCoreApiConstants.JoypadMaskId)
            return unchecked((short)(buttons & ushort.MaxValue));
        return id < maximumButtonCount && (buttons & (1u << checked((int)id))) != 0
            ? ExternalCoreApiConstants.ActiveState : ExternalCoreApiConstants.InactiveState;
    }

    /// <summary>Joint les commandes étendues au masque natif sans redéfinir la table de boutons commune.</summary>
    internal static short NativeJoypadState(EmulationControllerState controller, uint id, uint maximumButtonCount)
    {
        var buttons = controller.Buttons;
        foreach (var control in controller.Controls)
        {
            var name = control.Key == EmulationControllerCommandIds.Fire1 ? EmulationControllerCommandIds.A
                : control.Key == EmulationControllerCommandIds.Fire2 ? EmulationControllerCommandIds.B : control.Key;
            if (!ControllerButtons.TryGetValue(name, out var bit)) continue;
            var mask = 1u << bit;
            if (float.IsFinite(control.Value) && control.Value > .5f) buttons |= mask; else buttons &= ~mask;
        }
        return NativeJoypadState(buttons, id, maximumButtonCount);
    }

    /// <summary>Lit les deux sticks ou la pression des seize boutons du protocole natif.</summary>
    /// <remarks>Une pression explicite dans Controls prime sur le champ de gâchette puis sur le bouton numérique,
    /// comme dans les adaptations natives disposant déjà de boutons sensibles à la pression.</remarks>
    internal static short NativeAnalogState(EmulationControllerState controller, uint index, uint id)
    {
        if (index == ExternalCoreApiConstants.ButtonAnalogIndex)
        {
            if (id >= sizeof(ushort) * 8) return ExternalCoreApiConstants.InactiveState;
            float? pressure = null;
            foreach (var control in controller.Controls)
            {
                var command = control.Key == EmulationControllerCommandIds.Fire1 ? EmulationControllerCommandIds.A
                    : control.Key == EmulationControllerCommandIds.Fire2 ? EmulationControllerCommandIds.B : control.Key;
                if (ControllerButtonIndex(command) == id) pressure = control.Value;
            }
            if (pressure is { } value) return float.IsFinite(value) ? (short)Math.Round(Math.Clamp(value, 0f, 1f) * short.MaxValue) : (short)0;
            var trigger = id switch { EmulationInputMappingConstants.L2Index => controller.LeftTrigger, EmulationInputMappingConstants.R2Index => controller.RightTrigger, _ => (short)0 };
            return trigger > 0 ? trigger : NativeJoypadState(controller, id, sizeof(ushort) * 8) != 0 ? short.MaxValue : (short)0;
        }
        return (index, id) switch
        {
            (ExternalCoreApiConstants.LeftAnalogIndex, ExternalCoreApiConstants.AnalogXId) => controller.LeftX,
            (ExternalCoreApiConstants.LeftAnalogIndex, ExternalCoreApiConstants.AnalogYId) => controller.LeftY,
            (ExternalCoreApiConstants.RightAnalogIndex, ExternalCoreApiConstants.AnalogXId) => controller.RightX,
            (ExternalCoreApiConstants.RightAnalogIndex, ExternalCoreApiConstants.AnalogYId) => controller.RightY,
            _ => ExternalCoreApiConstants.InactiveState
        };
    }

    /// <summary>Lit les coordonnées absolues et commandes du pistolet ou du contact de pointage générique.</summary>
    /// <param name="controller">Entrées déjà projetées : LeftX et LeftY transportent les coordonnées absolues.</param>
    /// <param name="device">Classe native de pistolet ou de contact.</param>
    /// <param name="index">Index de contact ; seul le premier est représenté par cet état de contrôleur.</param>
    /// <param name="id">Coordonnée ou commande demandée dans cette classe.</param>
    /// <returns>Valeur native ; zéro pour un index ou une commande non représentés.</returns>
    /// <remarks>Le pistolet reprend B pour le tir, A/X/Y pour ses auxiliaires, et les commandes Start,
    /// Select, directions et Reload déjà utilisées par les adaptations. Le contact utilise A pour l’appui.
    /// Les extrémités des coordonnées signalent un point hors écran ; le service ne déplace ni n’accumule le pointeur.</remarks>
    internal static short NativePointingState(EmulationControllerState controller, uint device, uint index, uint id)
    {
        if (index != 0) return ExternalCoreApiConstants.InactiveState;
        var offscreen = controller.LeftX is short.MinValue or short.MaxValue || controller.LeftY is short.MinValue or short.MaxValue;
        short Button(string command) => NativeJoypadState(controller, (uint)ControllerButtonIndex(command), sizeof(ushort) * 8);
        if (device == ExternalCoreApiConstants.PointerDevice)
            return id switch
            {
                ExternalCoreApiConstants.PointerXId => controller.LeftX,
                ExternalCoreApiConstants.PointerYId => controller.LeftY,
                ExternalCoreApiConstants.PointerPressedId or ExternalCoreApiConstants.PointerCountId => Button(EmulationControllerCommandIds.A),
                ExternalCoreApiConstants.PointerOffscreenId => Boolean(offscreen),
                _ => ExternalCoreApiConstants.InactiveState
            };
        if (device != ExternalCoreApiConstants.LightGunDevice) return ExternalCoreApiConstants.InactiveState;
        return id switch
        {
            ExternalCoreApiConstants.LightGunScreenXId => controller.LeftX,
            ExternalCoreApiConstants.LightGunScreenYId => controller.LeftY,
            ExternalCoreApiConstants.LightGunOffscreenId => Boolean(offscreen),
            ExternalCoreApiConstants.LightGunTriggerId => Button(EmulationControllerCommandIds.B),
            ExternalCoreApiConstants.LightGunAuxiliaryAId => Button(EmulationControllerCommandIds.A),
            ExternalCoreApiConstants.LightGunAuxiliaryBId => Button(EmulationControllerCommandIds.X),
            ExternalCoreApiConstants.LightGunAuxiliaryCId => Button(EmulationControllerCommandIds.Y),
            ExternalCoreApiConstants.LightGunStartId => Button(EmulationControllerCommandIds.Start),
            ExternalCoreApiConstants.LightGunSelectId => Button(EmulationControllerCommandIds.Select),
            ExternalCoreApiConstants.LightGunUpId => Button(EmulationControllerCommandIds.Up),
            ExternalCoreApiConstants.LightGunDownId => Button(EmulationControllerCommandIds.Down),
            ExternalCoreApiConstants.LightGunLeftId => Button(EmulationControllerCommandIds.Left),
            ExternalCoreApiConstants.LightGunRightId => Button(EmulationControllerCommandIds.Right),
            ExternalCoreApiConstants.LightGunReloadId => Boolean(controller.Controls.TryGetValue(EmulationControllerCommandIds.Reload, out var reload) && float.IsFinite(reload) && reload > .5f),
            _ => ExternalCoreApiConstants.InactiveState
        };
    }

    private static short Boolean(bool value) => value ? ExternalCoreApiConstants.ActiveState : ExternalCoreApiConstants.InactiveState;
    private static short Clamp(int value) => (short)Math.Clamp(value, short.MinValue, short.MaxValue);

    internal static string? BindingDisplayValue(string resourceKey, string? invariant = null) =>
        invariant ?? (resourceKey.Contains('.') ? null : resourceKey);

    internal static EmulationInputSnapshot Freeze(EmulationInputSnapshot? snapshot)
    {
        snapshot ??= EmulationInputSnapshot.Empty;
        return snapshot with { Keys = new HashSet<EmulationKey>(snapshot.Keys), Pointer = snapshot.Pointer with { }, Pointers = snapshot.Pointers.ToArray(), Controllers = snapshot.Controllers.ToArray(), HostCharacters = snapshot.HostCharacters?.ToDictionary(item => item.Key, item => item.Value) };
    }

    internal static IReadOnlyList<EmulationPointerState> AccumulatePointers(IReadOnlyList<EmulationPointerState> previous, IReadOnlyList<EmulationPointerState> update) =>
        update.Count == 0 ? update : update.Select(pointer =>
        {
            var old = previous.FirstOrDefault(item => item.DeviceId == pointer.DeviceId);
            return old is null ? pointer : pointer with
            {
                DeltaX = SaturatingAdd(old.DeltaX, pointer.DeltaX), DeltaY = SaturatingAdd(old.DeltaY, pointer.DeltaY),
                Wheel = SaturatingAdd(old.Wheel, pointer.Wheel), HorizontalWheel = SaturatingAdd(old.HorizontalWheel, pointer.HorizontalWheel)
            };
        }).ToArray();

    internal static IReadOnlyList<EmulationPointerState> ConsumePointers(IReadOnlyList<EmulationPointerState> pointers) =>
        pointers.Any(item => item.DeltaX != 0 || item.DeltaY != 0 || item.Wheel != 0 || item.HorizontalWheel != 0)
            ? pointers.Select(item => item with { DeltaX = 0, DeltaY = 0, Wheel = 0, HorizontalWheel = 0 }).ToArray() : pointers;

    internal static IReadOnlyList<EmulationControllerState> AccumulateControllerPointers(IReadOnlyList<EmulationControllerState> previous, IReadOnlyList<EmulationControllerState> update) =>
        !update.Any(item => item.Pointer is not null) ? update : update.Select((item, index) =>
            item.Pointer is { } pointer && index < previous.Count && previous[index].Pointer is { } old
                ? item with { Pointer = pointer with
                {
                    DeltaX = SaturatingAdd(old.DeltaX, pointer.DeltaX), DeltaY = SaturatingAdd(old.DeltaY, pointer.DeltaY),
                    Wheel = SaturatingAdd(old.Wheel, pointer.Wheel), HorizontalWheel = SaturatingAdd(old.HorizontalWheel, pointer.HorizontalWheel)
                } } : item).ToArray();

    internal static IReadOnlyList<EmulationControllerState> ConsumeControllerPointers(IReadOnlyList<EmulationControllerState> controllers) =>
        !controllers.Any(item => item.Pointer is { } p && (p.DeltaX != 0 || p.DeltaY != 0 || p.Wheel != 0 || p.HorizontalWheel != 0))
            ? controllers : controllers.Select(item => item.Pointer is { } pointer
                ? item with { Pointer = pointer with { DeltaX = 0, DeltaY = 0, Wheel = 0, HorizontalWheel = 0 } } : item).ToArray();

    internal static int SaturatingAdd(int left, int right) => (int)Math.Clamp((long)left + right, int.MinValue, int.MaxValue);

    private static readonly IReadOnlyDictionary<string, int> ControllerButtons =
        new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            [EmulationControllerCommandIds.B] = EmulationInputMappingConstants.BIndex,
            [EmulationInputMappingConstants.ButtonB] = EmulationInputMappingConstants.BIndex,
            [EmulationControllerCommandIds.Y] = EmulationInputMappingConstants.YIndex,
            [EmulationInputMappingConstants.ButtonY] = EmulationInputMappingConstants.YIndex,
            [EmulationControllerCommandIds.Select] = EmulationInputMappingConstants.SelectIndex,
            [EmulationInputMappingConstants.View] = EmulationInputMappingConstants.SelectIndex,
            [EmulationControllerCommandIds.Start] = EmulationInputMappingConstants.StartIndex,
            [EmulationInputMappingConstants.Menu] = EmulationInputMappingConstants.StartIndex,
            [EmulationControllerCommandIds.Up] = EmulationInputMappingConstants.UpIndex,
            [EmulationInputMappingConstants.DPadUp] = EmulationInputMappingConstants.UpIndex,
            [EmulationControllerCommandIds.Down] = EmulationInputMappingConstants.DownIndex,
            [EmulationInputMappingConstants.DPadDown] = EmulationInputMappingConstants.DownIndex,
            [EmulationControllerCommandIds.Left] = EmulationInputMappingConstants.LeftIndex,
            [EmulationInputMappingConstants.DPadLeft] = EmulationInputMappingConstants.LeftIndex,
            [EmulationControllerCommandIds.Right] = EmulationInputMappingConstants.RightIndex,
            [EmulationInputMappingConstants.DPadRight] = EmulationInputMappingConstants.RightIndex,
            [EmulationControllerCommandIds.A] = EmulationInputMappingConstants.AIndex,
            [EmulationInputMappingConstants.ButtonA] = EmulationInputMappingConstants.AIndex,
            [EmulationControllerCommandIds.X] = EmulationInputMappingConstants.XIndex,
            [EmulationInputMappingConstants.ButtonX] = EmulationInputMappingConstants.XIndex,
            [EmulationControllerCommandIds.L] = EmulationInputMappingConstants.LIndex,
            [EmulationInputMappingConstants.LeftShoulder] = EmulationInputMappingConstants.LIndex,
            [EmulationControllerCommandIds.R] = EmulationInputMappingConstants.RIndex,
            [EmulationInputMappingConstants.RightShoulder] = EmulationInputMappingConstants.RIndex,
            [EmulationControllerCommandIds.L2] = EmulationInputMappingConstants.L2Index,
            [EmulationInputMappingConstants.LeftTrigger] = EmulationInputMappingConstants.L2Index,
            [EmulationControllerCommandIds.R2] = EmulationInputMappingConstants.R2Index,
            [EmulationInputMappingConstants.RightTrigger] = EmulationInputMappingConstants.R2Index,
            [EmulationControllerCommandIds.L3] = EmulationInputMappingConstants.L3Index,
            [EmulationInputMappingConstants.LeftStickClick] = EmulationInputMappingConstants.L3Index,
            [EmulationControllerCommandIds.R3] = EmulationInputMappingConstants.R3Index,
            [EmulationInputMappingConstants.RightStickClick] = EmulationInputMappingConstants.R3Index,
            [EmulationInputMappingConstants.XboxButton] = EmulationInputMappingConstants.GuideIndex,
            [EmulationInputMappingConstants.Guide] = EmulationInputMappingConstants.GuideIndex,
            [EmulationInputMappingConstants.Share] = EmulationInputMappingConstants.ShareIndex,
            [EmulationInputMappingConstants.PaddleLeft1] = EmulationInputMappingConstants.PaddleLeft1Index,
            [EmulationInputMappingConstants.PaddleLeft2] = EmulationInputMappingConstants.PaddleLeft2Index,
            [EmulationInputMappingConstants.PaddleRight1] = EmulationInputMappingConstants.PaddleRight1Index,
            [EmulationInputMappingConstants.PaddleRight2] = EmulationInputMappingConstants.PaddleRight2Index
        };

    internal static Dictionary<string, string> MouseBindings<TAction>(IReadOnlyDictionary<string, TAction>? mappings,
        TAction none) where TAction : struct, Enum =>
        (mappings ?? new Dictionary<string, TAction>()).Where(item => !EqualityComparer<TAction>.Default.Equals(item.Value, none))
            .ToDictionary(item => item.Value.ToString(), item => item.Key, StringComparer.Ordinal);

    internal static Dictionary<string, TAction>? CreateMouseMappings<TAction>(EmulationInputBindingSet? bindings,
        TAction none) where TAction : struct, Enum =>
        bindings?.Values.Where(item => !string.IsNullOrWhiteSpace(item.Value)
                && Enum.TryParse<TAction>(item.Key, true, out var action) && !EqualityComparer<TAction>.Default.Equals(action, none))
            .ToDictionary(item => item.Value, item => Enum.Parse<TAction>(item.Key, true), StringComparer.OrdinalIgnoreCase);

    internal static Dictionary<string, string> CopyNonEmptyBindings(IReadOnlyDictionary<string, string> values) =>
        values.Where(item => !string.IsNullOrWhiteSpace(item.Key) && !string.IsNullOrWhiteSpace(item.Value))
            .ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal);

    internal static bool HasInvalidBindings(IReadOnlyDictionary<string, string>? bindings,
        IReadOnlySet<string> commandIds, Func<string, bool> isValidSource) =>
        bindings?.Any(pair => !commandIds.Contains(pair.Key) || !isValidSource(pair.Value)) == true;

    internal static bool HasInvalidControllerPortNumbers(EmulationInputSettings settings, int count) =>
        settings.ControllerPorts.Count != count
        || !settings.ControllerPorts.Select(port => port.Number).Order().SequenceEqual(Enumerable.Range(1, count));

    internal static Dictionary<string, string> ResolveKeyboardBindings(IReadOnlyList<InputBindingDefinition> definitions,
        IReadOnlyDictionary<string, string>? input)
    {
        var bindings = definitions.ToDictionary(definition => definition.Id, definition => definition.DefaultBinding, StringComparer.Ordinal);
        foreach (var pair in input ?? new Dictionary<string, string>())
        {
            if (!bindings.ContainsKey(pair.Key) || !EmulationKeyboardBindingFunctions.IsValid(pair.Value))
                throw new ArgumentException(nameof(input));
            bindings[pair.Key] = pair.Value;
        }

        return bindings;
    }

    internal static Dictionary<string, string> ResolveBindings(IReadOnlyList<InputBindingDefinition> definitions,
        IReadOnlyDictionary<string, string>? values) =>
        definitions.ToDictionary(definition => definition.Id,
            definition => values?.GetValueOrDefault(definition.Id, definition.DefaultBinding) ?? definition.DefaultBinding,
            StringComparer.Ordinal);

    internal static TBinding[] CreateControllerBindings<TPeripheral, TBinding>(EmulationInputSettings settings,
        Func<int, TPeripheral, bool> supportsPeripheral,
        Func<EmulationControllerPort, TPeripheral, IReadOnlyDictionary<string, string>, TBinding> createBinding)
        where TPeripheral : struct, Enum =>
        settings.ControllerPorts.Select(port =>
        {
            if (!Enum.TryParse<TPeripheral>(port.SelectedControllerId, out var peripheral) || !supportsPeripheral(port.Number - 1, peripheral))
                throw new ArgumentException(nameof(settings));
            return createBinding(port, peripheral, new Dictionary<string, string>(port.Bindings.Values, StringComparer.Ordinal));
        }).ToArray();

    internal static IReadOnlySet<EmulationKey> MapKeyboard(IReadOnlySet<EmulationKey> keys, IReadOnlyDictionary<string, EmulationKey>? mappings)
    {
        if (mappings is null || mappings.Count == 0) return new HashSet<EmulationKey>(keys);
        var result = new HashSet<EmulationKey>();
        foreach (var key in keys)
        {
            var mapped = mappings.FirstOrDefault(item => item.Value == key);
            result.Add(!string.IsNullOrWhiteSpace(mapped.Key) && Enum.TryParse<EmulationKey>(mapped.Key, true, out var target) ? target : key);
        }
        return result;
    }

    internal static IReadOnlySet<EmulationKey> MapKeyboard(EmulationInputSnapshot snapshot, IReadOnlyDictionary<string, string>? mappings)
    {
        if (mappings is null || mappings.Count == 0) return new HashSet<EmulationKey>(snapshot.Keys);
        var simple = new Dictionary<string, EmulationKey>(StringComparer.Ordinal);
        foreach (var mapping in mappings)
        {
            var source = mapping.Value.StartsWith(EmulationInputMappingConstants.KeyboardPrefix, StringComparison.OrdinalIgnoreCase)
                ? mapping.Value[EmulationInputMappingConstants.KeyboardPrefix.Length..] : mapping.Value;
            if (Enum.TryParse<EmulationKey>(source, true, out var key)) simple[mapping.Key] = key;
        }
        var result = new HashSet<EmulationKey>(MapKeyboard(snapshot.Keys, simple));
        var controller = snapshot.Controllers.Count > 0 ? snapshot.Controllers[0] : EmulationControllerState.Empty;
        foreach (var mapping in mappings)
        {
            if (simple.ContainsKey(mapping.Key) || string.IsNullOrWhiteSpace(mapping.Value)) continue;
            if (Enum.TryParse<EmulationKey>(mapping.Key, true, out var target) && InputSourcePressure(mapping.Value, controller, snapshot) > .5f) result.Add(target);
        }
        return result;
    }

    internal static string? ParseControllerDeviceId(string? source)
    {
        if (source?.Contains('+') == true && !source.EndsWith('+'))
            source = source.Split('+', StringSplitOptions.TrimEntries).FirstOrDefault(part => part.StartsWith(EmulationInputMappingConstants.ControllerPrefix, StringComparison.OrdinalIgnoreCase));
        if (string.IsNullOrWhiteSpace(source) ||
            !source.StartsWith(EmulationInputMappingConstants.ControllerPrefix, StringComparison.OrdinalIgnoreCase)) return null;
        var controlSeparator = source.LastIndexOf(EmulationInputMappingConstants.SourceSeparator);
        return controlSeparator <= EmulationInputMappingConstants.ControllerPrefix.Length ? null : source[EmulationInputMappingConstants.ControllerPrefix.Length..controlSeparator];
    }

    internal static EmulationControllerState ResolveController(string? deviceId, IReadOnlyList<EmulationControllerState> controllers, int fallbackIndex)
    {
        if (!string.IsNullOrWhiteSpace(deviceId))
        {
            return FindController(deviceId, controllers) ?? EmulationControllerState.Empty;
        }
        return fallbackIndex >= 0 && fallbackIndex < controllers.Count ? controllers[fallbackIndex] : EmulationControllerState.Empty;
    }

    internal static EmulationControllerState ResolveSourceController(string source, IReadOnlyList<EmulationControllerState> controllers, EmulationControllerState fallback)
        => ResolveSourceController(source, controllers, fallback, fallbackWhenMissing: false);

    internal static EmulationControllerState ResolveSourceController(string source, IReadOnlyList<EmulationControllerState> controllers,
        EmulationControllerState fallback, bool fallbackWhenMissing)
    {
        var deviceId = ParseControllerDeviceId(source);
        if (deviceId is null) return fallback;
        if (!fallbackWhenMissing) return ResolveController(deviceId, controllers, -1);
        return FindController(deviceId, controllers) ?? fallback;
    }

    private static EmulationControllerState? FindController(
        string deviceId,
        IReadOnlyList<EmulationControllerState> controllers)
    {
        for (int index = 0; index < controllers.Count; index++)
        {
            var controller = controllers[index];

            if (string.Equals(
                controller.DeviceId,
                deviceId,
                StringComparison.OrdinalIgnoreCase))
            {
                return controller;
            }
        }

        for (int index = 0; index < controllers.Count; index++)
        {
            var controller = controllers[index];

            var aliases = controller.AlternateDeviceIds;

            for (int aliasIndex = 0;
                aliasIndex < aliases.Count;
                aliasIndex++)
            {
                if (string.Equals(
                    aliases[aliasIndex],
                    deviceId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return controller;
                }
            }
        }

        return null;
    }

    internal static short ApplyDeadZone(short value, int percent)
    {
        var threshold = short.MaxValue * percent / 100;
        return percent >= 100 || Math.Abs((int)value) <= threshold ? (short)0 : value;
    }

    /// <summary>Seuil de magnitude partagé par les associations et les projections analogiques.</summary>
    internal static float ApplyDeadZone(float value, int percent)
    {
        if (!float.IsFinite(value))
            return 0f;

        return value <= percent / 100f
            ? 0f
            : Math.Clamp(value, 0f, 1f);
    }

    internal static EmulationControllerState ApplyDeadZones(EmulationControllerState controller, int percent) =>
        controller with
        {
            LeftX = ApplyDeadZone(controller.LeftX, percent),
            LeftY = ApplyDeadZone(controller.LeftY, percent),
            RightX = ApplyDeadZone(controller.RightX, percent),
            RightY = ApplyDeadZone(controller.RightY, percent),
            LeftTrigger = ApplyDeadZone(controller.LeftTrigger, percent),
            RightTrigger = ApplyDeadZone(controller.RightTrigger, percent)
        };

    internal static bool TryRemovePrefix(string? value, string prefix, out string source)
    {
        source = string.Empty;
        if (string.IsNullOrWhiteSpace(value) || !value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
        source = value[prefix.Length..];
        return source.Length > 0;
    }

    internal static IReadOnlyDictionary<string, bool> PhysicalMouse(EmulationPointerState pointer) => new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
    {
        ["Left"] = pointer.Left, ["Right"] = pointer.Right, ["Middle"] = pointer.Middle,
        ["XButton1"] = pointer.ExtendedButton1, ["XButton2"] = pointer.ExtendedButton2,
        ["WheelUp"] = pointer.Wheel > 0, ["WheelDown"] = pointer.Wheel < 0,
        ["WheelLeft"] = pointer.HorizontalWheel < 0, ["WheelRight"] = pointer.HorizontalWheel > 0
    };

    internal static IReadOnlyDictionary<string, bool> PhysicalMouse(EmulationInputSnapshot snapshot)
    {
        var result = new Dictionary<string, bool>(PhysicalMouse(snapshot.Pointer), StringComparer.OrdinalIgnoreCase);
        foreach (var pointer in snapshot.Pointers)
            foreach (var pair in PhysicalMouse(pointer)) result[pointer.DeviceId + ":" + pair.Key] = pair.Value;
        return result;
    }

    private static readonly IReadOnlyDictionary<string, bool> NoMouse = new Dictionary<string, bool>();

    internal static float ControllerSourceValue(string source, EmulationControllerState controller)
        => ControllerControlValue(SourceControlName(source), controller);

    internal static float ControllerControlValue(string name, EmulationControllerState controller)
    {
        if (name is EmulationInputMappingConstants.LeftTrigger or EmulationControllerCommandIds.L2
            or EmulationInputMappingConstants.RightTrigger or EmulationControllerCommandIds.R2)
        {
            if (controller.Controls.TryGetValue(name, out var pressure))
                return float.IsFinite(pressure) ? Math.Clamp(pressure, 0f, 1f) : 0f;
            var trigger = name is EmulationInputMappingConstants.LeftTrigger or EmulationControllerCommandIds.L2 ? controller.LeftTrigger : controller.RightTrigger;
            if (trigger > 0) return (float)trigger / short.MaxValue;
        }
        if (ControllerButtons.TryGetValue(name, out var button))
            return (controller.Buttons & (1u << button)) != 0 ? 1f : 0f;
        if (name.EndsWith(EmulationInputMappingConstants.PositiveSuffix, StringComparison.OrdinalIgnoreCase)
            && controller.Controls.TryGetValue(name[..^EmulationInputMappingConstants.PositiveSuffix.Length], out var positive))
            return !float.IsFinite(positive) ? 0f
                : IsGenericAxisDirection(name) ? Math.Clamp(positive * 2f - 1f, 0f, 1f) : positive;
        if (name.EndsWith(EmulationInputMappingConstants.NegativeSuffix, StringComparison.OrdinalIgnoreCase)
            && controller.Controls.TryGetValue(name[..^EmulationInputMappingConstants.NegativeSuffix.Length], out var negative))
            return !float.IsFinite(negative) ? 0f
                : IsGenericAxisDirection(name) ? Math.Clamp(1f - negative * 2f, 0f, 1f) : -negative;
        if (controller.Controls.TryGetValue(name, out var value)) return value;
        return name switch
        {
            EmulationControllerCommandIds.LeftStickLeft => -controller.LeftX,
            EmulationControllerCommandIds.LeftStickRight => controller.LeftX,
            EmulationControllerCommandIds.LeftStickUp => -controller.LeftY,
            EmulationControllerCommandIds.LeftStickDown => controller.LeftY,
            EmulationControllerCommandIds.RightStickLeft => -controller.RightX,
            EmulationControllerCommandIds.RightStickRight => controller.RightX,
            EmulationControllerCommandIds.RightStickUp => -controller.RightY,
            EmulationControllerCommandIds.RightStickDown => controller.RightY,
            _ => 0f
        };
    }

    internal static bool IsControllerSourcePressed(string source, EmulationControllerState controller) => IsControllerSourcePressed(source, controller, ControllerSourceValue(source, controller));

    internal static bool IsControllerSourcePressed(string source, EmulationControllerState controller, float value)
    {
        if (!float.IsFinite(value))
            return false;

        var name = SourceControlName(source);
        if (IsGenericAxisDirection(name))
            return value > EmulationInputMappingConstants.PressedThreshold;
        if (ControllerButtons.ContainsKey(name))
            return value > EmulationInputMappingConstants.PressedThreshold;
        if (name.EndsWith(EmulationInputMappingConstants.PositiveSuffix, StringComparison.OrdinalIgnoreCase))
            return value > EmulationInputMappingConstants.PositiveThreshold;
        if (name.EndsWith(EmulationInputMappingConstants.NegativeSuffix, StringComparison.OrdinalIgnoreCase))
            return value > -EmulationInputMappingConstants.NegativeThreshold;
        if (controller.Controls.ContainsKey(name))
            return value > EmulationInputMappingConstants.PressedThreshold;
        return value > EmulationInputMappingConstants.AnalogThreshold;
    }

    private static bool IsGenericAxisDirection(string name)
    {
        var suffix = name.EndsWith(EmulationInputMappingConstants.PositiveSuffix, StringComparison.OrdinalIgnoreCase)
            ? EmulationInputMappingConstants.PositiveSuffix
            : name.EndsWith(EmulationInputMappingConstants.NegativeSuffix, StringComparison.OrdinalIgnoreCase) ? EmulationInputMappingConstants.NegativeSuffix : string.Empty;
        var numberLength = name.Length - EmulationInputMappingConstants.AxisPrefix.Length - suffix.Length;
        return suffix.Length > 0 && numberLength > 0 && name.StartsWith(EmulationInputMappingConstants.AxisPrefix, StringComparison.OrdinalIgnoreCase)
            && int.TryParse(name.AsSpan(EmulationInputMappingConstants.AxisPrefix.Length, numberLength), out var index) && index >= 0;
    }

    private static string SourceControlName(string source) => source.Split(EmulationInputMappingConstants.SourceSeparator, StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? string.Empty;

    internal static short MapControllerAxis(IReadOnlyDictionary<string, string> mappings, string positiveCommand, string negativeCommand,
        EmulationControllerState controller, IReadOnlyList<EmulationControllerState> physical, IReadOnlySet<EmulationKey> keys, IReadOnlyDictionary<string, bool> mouse, int deadZone = 0)
    {
        var positive = mappings.TryGetValue(positiveCommand, out var positiveSource) ? SourcePressure(positiveSource, controller, physical, keys, mouse, deadZone) : 0f;
        var negative = mappings.TryGetValue(negativeCommand, out var negativeSource) ? SourcePressure(negativeSource, controller, physical, keys, mouse, deadZone) : 0f;
        var value = positive - negative;
        return (short)Math.Round(value >= 0f ? value * short.MaxValue : -value * short.MinValue);
    }

    internal static short MapControllerPressure(IReadOnlyDictionary<string, string> mappings, string command, EmulationControllerState controller,
        IReadOnlyList<EmulationControllerState> physical, IReadOnlySet<EmulationKey> keys, IReadOnlyDictionary<string, bool> mouse, int deadZone = 0) =>
        mappings.TryGetValue(command, out var source) ? (short)Math.Round(SourcePressure(source, controller, physical, keys, mouse, deadZone) * short.MaxValue) : (short)0;

    private static float SourcePressure(string source, EmulationControllerState controller, IReadOnlyList<EmulationControllerState> physical,
        IReadOnlySet<EmulationKey> keys, IReadOnlyDictionary<string, bool> mouse, int deadZone = 0)
    {
        if (string.IsNullOrWhiteSpace(source)) return 0f;
        if (source.Contains('+') && !source.EndsWith('+')) return source.Split('+', StringSplitOptions.TrimEntries).Min(part => SourcePressure(
            part.Contains(':') ? part : EmulationInputMappingConstants.KeyboardPrefix + part, controller, physical, keys, mouse, deadZone));
        if (source.StartsWith(EmulationInputMappingConstants.KeyboardPrefix, StringComparison.OrdinalIgnoreCase))
            return EmulationKeyboardBindingFunctions.IsPressed(source, keys) ? 1f : 0f;
        if (source.StartsWith(EmulationInputMappingConstants.MousePrefix, StringComparison.OrdinalIgnoreCase))
            return mouse.GetValueOrDefault(source[EmulationInputMappingConstants.MousePrefix.Length..]) ? 1f : 0f;
        var selected = ResolveSourceController(source, physical, controller);
        var value = ControllerSourcePressure(source, selected);
        return deadZone > 0 ? ApplyDeadZone(value, deadZone) : value;
    }

    internal static float InputSourcePressure(string source, EmulationControllerState controller, EmulationInputSnapshot snapshot) => SourcePressure(
        source.Contains(':') ? source : EmulationInputMappingConstants.KeyboardPrefix + source, controller, snapshot.Controllers, snapshot.Keys,
        source.Contains(EmulationInputMappingConstants.MousePrefix, StringComparison.OrdinalIgnoreCase) ? PhysicalMouse(snapshot) : NoMouse);

    internal static float InputSourcePressure(string source, EmulationControllerState controller, IReadOnlyList<EmulationControllerState> physical,
        IReadOnlySet<EmulationKey> keys, IReadOnlyDictionary<string, bool> mouse) => SourcePressure(source, controller, physical, keys, mouse);

    internal static float ControllerSourcePressure(
        string source,
        EmulationControllerState controller)
        => ControllerControlPressure(
            SourceControlName(source),
            controller);

    internal static float ControllerControlPressure(
        string name,
        EmulationControllerState controller)
    {
        var pressure = ControllerControlValue(name, controller);

        var rawStick = !controller.Controls.ContainsKey(name)
            && name is
                EmulationControllerCommandIds.LeftStickLeft
                or EmulationControllerCommandIds.LeftStickRight
                or EmulationControllerCommandIds.LeftStickUp
                or EmulationControllerCommandIds.LeftStickDown
                or EmulationControllerCommandIds.RightStickLeft
                or EmulationControllerCommandIds.RightStickRight
                or EmulationControllerCommandIds.RightStickUp
                or EmulationControllerCommandIds.RightStickDown;

        if (rawStick || Math.Abs(pressure) > 1f)
            pressure /= short.MaxValue;

        return float.IsFinite(pressure)
            ? Math.Clamp(pressure, 0f, 1f)
            : 0f;
    }

    internal static float PreparedControllerPressure(
        EmulationPeripheralInputSource source,
        EmulationControllerState controller)
    {
        if (source.ControlId is not { } name)
            return 0f;

        if (source.AxisControlId is { } axisId
            && controller.Controls.TryGetValue(axisId, out var axisValue))
        {
            if (!float.IsFinite(axisValue))
                return 0f;

            float pressure;

            if (source.IsGenericAxis)
            {
                pressure = source.AxisDirection > 0
                    ? axisValue * 2f - 1f
                    : 1f - axisValue * 2f;
            }
            else
            {
                pressure = source.AxisDirection > 0
                    ? axisValue
                    : -axisValue;

                if (Math.Abs(pressure) > 1f)
                    pressure /= short.MaxValue;
            }

            return float.IsFinite(pressure)
                ? Math.Clamp(pressure, 0f, 1f)
                : 0f;
        }

        return ControllerControlPressure(name, controller);
    }

    internal static string? OppositeControllerAxisSource(string source)
    {
        if (source.StartsWith(EmulationPointerCommandIds.MousePrefix, StringComparison.OrdinalIgnoreCase))
        {
            int separator = source.LastIndexOf(':');
            string? command = source[(separator + 1)..] switch
            {
                EmulationPointerCommandIds.MoveLeft => EmulationPointerCommandIds.MoveRight,
                EmulationPointerCommandIds.MoveRight => EmulationPointerCommandIds.MoveLeft,
                EmulationPointerCommandIds.MoveUp => EmulationPointerCommandIds.MoveDown,
                EmulationPointerCommandIds.MoveDown => EmulationPointerCommandIds.MoveUp,
                _ => null
            };
            return command is null ? null : source[..(separator + 1)] + command;
        }
        if (source.Contains('+') && !source.EndsWith('+'))
        {
            var parts = source.Split('+', StringSplitOptions.TrimEntries);
            var found = false;
            for (var index = 0; index < parts.Length; index++)
                if (OppositeControllerAxisSource(parts[index]) is { } oppositePart)
                {
                    parts[index] = oppositePart;
                    found = true;
                }
            return found ? string.Join("+", parts) : null;
        }
        if (!source.StartsWith(EmulationInputMappingConstants.ControllerPrefix, StringComparison.OrdinalIgnoreCase)) return null;
        var name = SourceControlName(source);
        string? opposite = name switch
        {
            EmulationControllerCommandIds.LeftStickLeft => EmulationControllerCommandIds.LeftStickRight,
            EmulationControllerCommandIds.LeftStickRight => EmulationControllerCommandIds.LeftStickLeft,
            EmulationControllerCommandIds.LeftStickUp => EmulationControllerCommandIds.LeftStickDown,
            EmulationControllerCommandIds.LeftStickDown => EmulationControllerCommandIds.LeftStickUp,
            EmulationControllerCommandIds.RightStickLeft => EmulationControllerCommandIds.RightStickRight,
            EmulationControllerCommandIds.RightStickRight => EmulationControllerCommandIds.RightStickLeft,
            EmulationControllerCommandIds.RightStickUp => EmulationControllerCommandIds.RightStickDown,
            EmulationControllerCommandIds.RightStickDown => EmulationControllerCommandIds.RightStickUp,
            _ => null
        };
        if (IsGenericAxisDirection(name))
        {
            if (name.EndsWith(EmulationInputMappingConstants.PositiveSuffix, StringComparison.OrdinalIgnoreCase))
                opposite = name[..^EmulationInputMappingConstants.PositiveSuffix.Length] + EmulationInputMappingConstants.NegativeSuffix;
            else if (name.EndsWith(EmulationInputMappingConstants.NegativeSuffix, StringComparison.OrdinalIgnoreCase))
                opposite = name[..^EmulationInputMappingConstants.NegativeSuffix.Length] + EmulationInputMappingConstants.PositiveSuffix;
        }
        return opposite is null ? null : source[..^name.Length] + opposite;
    }

    internal static bool IsMappedInputPressed(string mapping, EmulationControllerState controller, EmulationInputSnapshot snapshot)
    {
        if (mapping.Contains('+') && !mapping.EndsWith('+')) return EmulationInputMappingFunctions.InputSourcePressure(mapping, controller, snapshot) > .5f;
        if (mapping.StartsWith(EmulationInputMappingConstants.KeyboardPrefix, StringComparison.OrdinalIgnoreCase))
            return Enum.TryParse<EmulationKey>(mapping[EmulationInputMappingConstants.KeyboardPrefix.Length..], out var key)
                && snapshot.Keys.Contains(key);
        if (mapping.StartsWith(EmulationInputMappingConstants.MousePrefix, StringComparison.OrdinalIgnoreCase))
            return InputSourcePressure(mapping, controller, snapshot) > .5f;
        return mapping.StartsWith(EmulationInputMappingConstants.ControllerPrefix, StringComparison.OrdinalIgnoreCase)
            && EmulationInputMappingFunctions.IsControllerSourcePressed(mapping, controller);
    }

    internal static short NormalizedAxis(float value) => (short)(Math.Clamp(value, -1f, 1f) * short.MaxValue);

    internal static float MappedInputMagnitude(string mapping, EmulationControllerState controller, EmulationInputSnapshot snapshot, int deadZone)
    {
        if (mapping.Contains('+') && !mapping.EndsWith('+'))
        {
            var combined = EmulationInputMappingFunctions.InputSourcePressure(mapping, controller, snapshot);
            return ApplyDeadZone(combined, deadZone);
        }
        if (!mapping.StartsWith(EmulationInputMappingConstants.ControllerPrefix, StringComparison.OrdinalIgnoreCase))
            return IsMappedInputPressed(mapping, controller, snapshot) ? 1f : 0f;
        var value = EmulationInputMappingFunctions.ControllerSourcePressure(mapping, controller);
        return ApplyDeadZone(value, deadZone);
    }
}
