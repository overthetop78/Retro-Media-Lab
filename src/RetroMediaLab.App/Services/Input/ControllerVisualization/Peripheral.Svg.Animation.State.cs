using RetroMediaLab.App.Contracts.Input.ControllerVisualization;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal sealed class PeripheralSvgAnimationState
{
    private PeripheralSvgAnimationValue[]
        _previous = [];

    internal bool HasChanged(
        IReadOnlyList<PeripheralSvgAnimationValue> values)
    {
        if (_previous.Length != values.Count)
            return true;

        for (int index = 0;
             index < values.Count;
             index++)
        {
            if (_previous[index] != values[index])
                return true;
        }

        return false;
    }

    internal void Update(
        IReadOnlyList<PeripheralSvgAnimationValue> values)
    {
        if (_previous.Length != values.Count)
        {
            _previous =
                new PeripheralSvgAnimationValue[
                    values.Count];
        }

        for (int index = 0;
             index < values.Count;
             index++)
        {
            _previous[index] = values[index];
        }
    }

    internal void Clear()
    {
        _previous = [];
    }
}
