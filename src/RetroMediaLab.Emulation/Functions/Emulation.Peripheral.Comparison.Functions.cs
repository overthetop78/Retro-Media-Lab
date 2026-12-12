namespace RetroMediaLab.Emulation.Functions;

internal static class EmulationPeripheralComparisonFunctions
{
    internal static bool AreEquivalent(
        EmulationPeripheralPreparedPort first,
        EmulationPeripheralPreparedPort second)
    {
        if (!string.Equals(
                first.PortId,
                second.PortId,
                StringComparison.Ordinal)
            || !string.Equals(
                first.Peripheral.Id,
                second.Peripheral.Id,
                StringComparison.Ordinal)
            || first.PointerSettings != second.PointerSettings)
        {
            return false;
        }

        if (first.Peripheral.Direction
                != second.Peripheral.Direction
            || first.Peripheral.Category
                != second.Peripheral.Category)
        {
            return false;
        }

        if (!first.Peripheral.InputDefinitions.SequenceEqual(
                second.Peripheral.InputDefinitions)
            || !first.Peripheral.OutputDefinitions.SequenceEqual(
                second.Peripheral.OutputDefinitions))
        {
            return false;
        }

        if (!DictionaryEquals(
                first.InputBindings,
                second.InputBindings)
            || !DictionaryEquals(
                first.OutputBindings,
                second.OutputBindings))
        {
            return false;
        }

        if (first.Axes.Count != second.Axes.Count)
            return false;

        for (int index = 0; index < first.Axes.Count; index++)
        {
            var left = first.Axes[index];
            var right = second.Axes[index];

            if (left.Definition != right.Definition
                || !AxisSourcesEqual(left.ControllerSource, right.ControllerSource)
                || left.Inverted != right.Inverted
                || !string.Equals(
                    left.SystemPointerSource,
                    right.SystemPointerSource,
                    StringComparison.Ordinal)
                || !string.Equals(
                    left.NegativeBinding,
                    right.NegativeBinding,
                    StringComparison.Ordinal)
                || !string.Equals(
                    left.PositiveBinding,
                    right.PositiveBinding,
                    StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static bool DictionaryEquals<T>(
        IReadOnlyDictionary<string, T> first,
        IReadOnlyDictionary<string, T> second)
    {
        if (first.Count != second.Count)
            return false;

        var comparer = EqualityComparer<T>.Default;

        foreach (var pair in first)
        {
            if (!second.TryGetValue(pair.Key, out var value)
                || !comparer.Equals(pair.Value, value))
            {
                return false;
            }
        }

        return true;
    }
    private static bool AxisSourcesEqual(
        EmulationPeripheralAxisSource? first,
        EmulationPeripheralAxisSource? second)
    {
        if (first is not { } left)
            return second is null;

        if (second is not { } right)
            return false;

        return string.Equals(
                left.DeviceId,
                right.DeviceId,
                StringComparison.OrdinalIgnoreCase)
            && string.Equals(
                left.NegativeSource,
                right.NegativeSource,
                StringComparison.OrdinalIgnoreCase)
            && string.Equals(
                left.PositiveSource,
                right.PositiveSource,
                StringComparison.OrdinalIgnoreCase);
    }
}
