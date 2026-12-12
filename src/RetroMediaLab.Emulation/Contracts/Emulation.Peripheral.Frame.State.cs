using System.Collections.ObjectModel;

namespace RetroMediaLab.Emulation.Contracts;

public sealed class EmulationPeripheralFrameState
{
    private readonly EmulationPeripheralState[] _ports;

    private readonly Dictionary<
        string,
        EmulationPeripheralState> _portsById;

    public IReadOnlyList<EmulationPeripheralState> Ports { get; }

    internal EmulationPeripheralFrameState(
        IReadOnlyList<EmulationPeripheralPreparedPort> prepared,
        EmulationPeripheralFrameState? previous = null)
    {
        _ports = new EmulationPeripheralState[prepared.Count];

        _portsById = new Dictionary<
            string,
            EmulationPeripheralState>(
                prepared.Count,
                StringComparer.Ordinal);

        for (int index = 0; index < prepared.Count; index++)
        {
            var definition = prepared[index];

            var existing = previous?.GetPort(definition.PortId);

            var state = existing is not null
                && EmulationPeripheralComparisonFunctions.AreEquivalent(
                    existing.Prepared,
                    definition)
                ? existing
                : new EmulationPeripheralState(definition);

            _ports[index] = state;

            _portsById.Add(state.PortId, state);
        }

        Ports = new ReadOnlyCollection<
            EmulationPeripheralState>(_ports);

        if (previous is null)
            return;

        foreach (var oldPort in previous.Ports)
        {
            if (!_portsById.TryGetValue(
                    oldPort.PortId,
                    out var current)
                || !ReferenceEquals(oldPort, current))
            {
                oldPort.Reset();
            }
        }
    }

    public EmulationPeripheralState? GetPort(string portId)
        => _portsById.GetValueOrDefault(portId);

    public EmulationPeripheralState? GetPort(int index)
        => (uint)index < (uint)_ports.Length
            ? _ports[index]
            : null;

    internal void Reset()
    {
        for (int index = 0; index < _ports.Length; index++)
            _ports[index].Reset();
    }
}

