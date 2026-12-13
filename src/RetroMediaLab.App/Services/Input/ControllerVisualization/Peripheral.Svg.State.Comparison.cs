using RetroMediaLab.App.Contracts.Input.ControllerVisualization;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal static class PeripheralSvgStateComparison
{
    internal static bool AreEqual(PeripheralSvgState left, PeripheralSvgState right)
    {
        if (ReferenceEquals(left, right))
            return true;

        if (left.CommandValues.Count != right.CommandValues.Count
            || left.PhysicalValues.Count != right.PhysicalValues.Count)
            return false;

        foreach (var item in left.CommandValues)
        {
            if (!right.CommandValues.TryGetValue(item.Key, out float value)
                || !item.Value.Equals(value))
                return false;
        }

        for (int index = 0; index < left.PhysicalValues.Count; index++)
        {
            if (left.PhysicalValues[index] != right.PhysicalValues[index])
                return false;
        }

        return true;
    }
}
