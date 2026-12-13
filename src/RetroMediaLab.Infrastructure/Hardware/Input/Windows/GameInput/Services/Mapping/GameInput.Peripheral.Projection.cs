using RetroMediaLab.Infrastructure.Hardware.Input.Contracts;
using RetroMediaLab.Infrastructure.Hardware.Input.Services;

namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;

internal sealed class GameInputPeripheralProjection
{
    private readonly Dictionary<string, float>
        _sources = new(StringComparer.Ordinal);

    internal PeripheralControlValue[] Project(
        GameInputLiveState state,
        PeripheralPhysicalMapping mapping)
    {
        GameInputPeripheralControlMapper.Map(
            state,
            _sources);

        var destination =
            new PeripheralControlValue[
                mapping.Controls.Count];

        PeripheralPhysicalControlProjection.Project(
            mapping.Controls,
            _sources,
            destination);

        return destination;
    }
}
