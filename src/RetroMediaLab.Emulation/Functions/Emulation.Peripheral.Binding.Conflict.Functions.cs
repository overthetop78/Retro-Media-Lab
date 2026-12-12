namespace RetroMediaLab.Emulation.Functions;

internal static class EmulationPeripheralBindingConflictFunctions
{
    private sealed record Entry(
        EmulationPeripheralBindingTarget Target,
        EmulationControllerCategory Category,
        string Binding,
        bool IsAxis);

    internal static IReadOnlyList<EmulationPeripheralBindingConflict>
        Validate(
            EmulationPeripheralSettings settings,
            IReadOnlyCollection<string> reservedBindings,
            Func<string, string, bool> conflicts,
            Func<string, bool>? isReserved = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(reservedBindings);
        ArgumentNullException.ThrowIfNull(conflicts);

        var result =
            new List<EmulationPeripheralBindingConflict>();

        var entries = new List<Entry>();

        var ports =
            EmulationPeripheralTopologyFunctions.Resolve(settings);

        foreach (var port in ports)
        {
            if (port.SelectedPeripheral is not { } peripheral)
                continue;

            foreach (var definition in peripheral.InputDefinitions)
            {
                var binding =
                    EmulationPeripheralConfigurationFunctions
                        .GetInputBinding(port.Bindings, definition);

                if (string.IsNullOrWhiteSpace(binding))
                    continue;

                var target = new EmulationPeripheralBindingTarget(
                    port.Port.Id,
                    peripheral.Id,
                    definition.Id);

                try
                {
                    EmulationPeripheralBindingFunctions
                        .Compile(binding);
                }
                catch (ArgumentException)
                {
                    result.Add(new(
                        EmulationPeripheralBindingConflictKind.Invalid,
                        target,
                        binding));

                    continue;
                }

                entries.Add(new Entry(
                    target,
                    peripheral.Category,
                    binding,
                    false));
            }

            var pointerSettings =
                EmulationPeripheralConfigurationFunctions
                    .GetPointerSettings(port.Bindings, peripheral);

            foreach (var definition in peripheral.AxisDefinitions)
            {
                var binding =
                    EmulationPeripheralConfigurationFunctions
                        .GetAxisBinding(port.Bindings, definition);

                if (string.IsNullOrWhiteSpace(binding))
                    continue;

                var target = new EmulationPeripheralBindingTarget(
                    port.Port.Id,
                    peripheral.Id,
                    definition.Id,
                    IsAxis: true);

                if (binding is
                    EmulationPeripheralConstants.SystemPointerX
                    or EmulationPeripheralConstants.SystemPointerY)
                {
                    if (pointerSettings is null)
                    {
                        result.Add(new(
                            EmulationPeripheralBindingConflictKind.Invalid,
                            target,
                            binding));

                        continue;
                    }

                    if (!pointerSettings.UseSystemPointer)
                        continue;
                }
                else if (EmulationPeripheralAxisFunctions
                    .ResolveAxisSource(binding) is null)
                {
                    result.Add(new(
                        EmulationPeripheralBindingConflictKind.Invalid,
                        target,
                        binding));

                    continue;
                }

                entries.Add(new Entry(
                    target,
                    peripheral.Category,
                    binding,
                    true));
            }
        }

        for (int firstIndex = 0;
            firstIndex < entries.Count;
            firstIndex++)
        {
            var first = entries[firstIndex];

            ValidateReserved(
                first,
                reservedBindings,
                conflicts,
                isReserved,
                result);

            for (int secondIndex = firstIndex + 1;
                secondIndex < entries.Count;
                secondIndex++)
            {
                var second = entries[secondIndex];

                if (IsAllowedSharing(first, second))
                    continue;

                if (!BindingsConflict(first, second, conflicts))
                    continue;

                result.Add(new(
                    EmulationPeripheralBindingConflictKind.Duplicate,
                    first.Target,
                    first.Binding,
                    second.Target));

                result.Add(new(
                    EmulationPeripheralBindingConflictKind.Duplicate,
                    second.Target,
                    second.Binding,
                    first.Target));
            }
        }

        return result.AsReadOnly();
    }

    private static void ValidateReserved(
        Entry entry,
        IReadOnlyCollection<string> reservedBindings,
        Func<string, string, bool> conflicts,
        Func<string, bool>? isReserved,
        List<EmulationPeripheralBindingConflict> result)
    {
        if (!entry.IsAxis
            && isReserved?.Invoke(entry.Binding) == true)
        {
            result.Add(new(
                EmulationPeripheralBindingConflictKind.Reserved,
                entry.Target,
                entry.Binding));
        }

        foreach (var reserved in reservedBindings)
        {
            if (string.IsNullOrWhiteSpace(reserved))
                continue;

            bool conflict = entry.IsAxis
                ? AxisConflictsWithBinding(
                    entry.Binding,
                    reserved,
                    conflicts)
                : conflicts(entry.Binding, reserved);

            if (!conflict)
                continue;

            result.Add(new(
                EmulationPeripheralBindingConflictKind.Reserved,
                entry.Target,
                entry.Binding,
                ReservedBinding: reserved));
        }
    }

    private static bool IsAllowedSharing(
        Entry first,
        Entry second)
    {
        if (string.Equals(
            first.Target.PortId,
            second.Target.PortId,
            StringComparison.Ordinal))
        {
            return false;
        }

        bool firstKeyboard =
            first.Category == EmulationControllerCategory.Keyboard;

        bool secondKeyboard =
            second.Category == EmulationControllerCategory.Keyboard;

        if (firstKeyboard == secondKeyboard)
            return false;

        var other = firstKeyboard ? second : first;

        if (other.Category is not (
            EmulationControllerCategory.Gamepad
            or EmulationControllerCategory.Joystick
            or EmulationControllerCategory.FlightSimulation
            or EmulationControllerCategory.RacingSimulation))
        {
            return false;
        }

        return IsKeyboardBinding(first.Binding)
            && IsKeyboardBinding(second.Binding);
    }

    private static bool IsKeyboardBinding(string binding)
    {
        if (string.IsNullOrWhiteSpace(binding))
            return false;

        var compiled =
            EmulationPeripheralBindingFunctions.Compile(binding);

        if (!compiled.IsAssigned)
            return false;

        foreach (var source in compiled.Sources)
        {
            if (source.Kind is not (
                EmulationPeripheralInputSourceKind.Keyboard
                or EmulationPeripheralInputSourceKind.KeyboardControl
                or EmulationPeripheralInputSourceKind.KeyboardAlt
                or EmulationPeripheralInputSourceKind.KeyboardShift))
            {
                return false;
            }
        }

        return true;
    }

    private static bool BindingsConflict(
        Entry first,
        Entry second,
        Func<string, string, bool> conflicts)
    {
        if (first.IsAxis && second.IsAxis)
        {
            return AxesConflict(
                first.Binding,
                second.Binding,
                conflicts);
        }

        if (first.IsAxis)
        {
            return AxisConflictsWithBinding(
                first.Binding,
                second.Binding,
                conflicts);
        }

        if (second.IsAxis)
        {
            return AxisConflictsWithBinding(
                second.Binding,
                first.Binding,
                conflicts);
        }

        return conflicts(first.Binding, second.Binding);
    }

    private static bool AxesConflict(
        string first,
        string second,
        Func<string, string, bool> conflicts)
    {
        if (string.Equals(
            first,
            second,
            StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var source =
            EmulationPeripheralAxisFunctions.ResolveAxisSource(second);

        if (source is not { } axis)
            return false;

        return AxisConflictsWithBinding(
                   first,
                   axis.NegativeSource,
                   conflicts)
            || AxisConflictsWithBinding(
                   first,
                   axis.PositiveSource,
                   conflicts);
    }

    private static bool AxisConflictsWithBinding(
        string axisBinding,
        string inputBinding,
        Func<string, string, bool> conflicts)
    {
        if (string.IsNullOrWhiteSpace(inputBinding))
            return false;

        if (string.Equals(
            axisBinding,
            inputBinding,
            StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var source =
            EmulationPeripheralAxisFunctions
                .ResolveAxisSource(axisBinding);

        if (source is not { } axis)
            return false;

        return MatchesDirection(
                   axis.NegativeSource,
                   inputBinding,
                   conflicts)
            || MatchesDirection(
                   axis.PositiveSource,
                   inputBinding,
                   conflicts);
    }

    private static bool MatchesDirection(
        string direction,
        string binding,
        Func<string, string, bool> conflicts)
    {
        if (string.IsNullOrEmpty(direction))
            return false;

        if (conflicts(direction, binding))
            return true;

        foreach (var part in binding.Split(
            EmulationPeripheralConstants.ChordSeparator,
            StringSplitOptions.TrimEntries
            | StringSplitOptions.RemoveEmptyEntries))
        {
            if (conflicts(direction, part))
                return true;
        }

        return false;
    }
}

