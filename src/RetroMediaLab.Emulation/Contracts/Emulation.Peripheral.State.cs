namespace RetroMediaLab.Emulation.Contracts;

public sealed class EmulationPeripheralState
{
    private readonly Dictionary<string, int> _inputIndices;
    private readonly Dictionary<string, int> _axisIndices;

    private readonly EmulationPeripheralPreparedBinding[] _bindings;
    private readonly int[] _negativeIndices;
    private readonly int[] _positiveIndices;

    private readonly float[] _inputs;
    private readonly float[] _axes;
    private readonly int[] _movements;
    private readonly EmulationInputAxisState[] _axisStates;

    public EmulationPeripheralPreparedPort Prepared { get; }

    public string PortId => Prepared.PortId;

    public string PeripheralId => Prepared.Peripheral.Id;

    internal int InputCount => _inputs.Length;

    internal int AxisCount => _axes.Length;

    internal EmulationPeripheralState(
        EmulationPeripheralPreparedPort prepared)
    {
        Prepared = prepared;

        var definitions = prepared.Peripheral.InputDefinitions;

        _inputIndices = new Dictionary<string, int>(
            definitions.Count,
            StringComparer.Ordinal);

        _axisIndices = new Dictionary<string, int>(
            prepared.Axes.Count,
            StringComparer.Ordinal);

        _bindings =
            new EmulationPeripheralPreparedBinding[definitions.Count];

        _negativeIndices = new int[prepared.Axes.Count];
        _positiveIndices = new int[prepared.Axes.Count];

        _inputs = new float[definitions.Count];
        _axes = new float[prepared.Axes.Count];
        _movements = new int[prepared.Axes.Count];

        _axisStates =
            new EmulationInputAxisState[prepared.Axes.Count];

        for (int index = 0; index < definitions.Count; index++)
        {
            var id = definitions[index].Id;

            _inputIndices.Add(id, index);

            _bindings[index] = prepared.CompiledInputs[id];
        }

        for (int index = 0; index < prepared.Axes.Count; index++)
        {
            var definition = prepared.Axes[index].Definition;

            _axisIndices.Add(definition.Id, index);

            _negativeIndices[index] =
                definition.NegativeCommandId is { } negativeId
                    ? GetInputIndex(negativeId)
                    : -1;

            _positiveIndices[index] =
                definition.PositiveCommandId is { } positiveId
                    ? GetInputIndex(positiveId)
                    : -1;
        }
    }

    public int GetInputIndex(string commandId)
        => _inputIndices.TryGetValue(commandId, out var index)
            ? index
            : -1;

    public int GetAxisIndex(string axisId)
        => _axisIndices.TryGetValue(axisId, out var index)
            ? index
            : -1;

    public float GetInput(string commandId)
        => GetInput(GetInputIndex(commandId));

    public float GetInput(int index)
        => (uint)index < (uint)_inputs.Length
            ? _inputs[index]
            : 0f;

    public bool IsPressed(string commandId)
        => IsPressed(GetInputIndex(commandId));

    public bool IsPressed(int index)
        => GetInput(index)
            > EmulationInputMappingConstants.PressedThreshold;

    public float GetAxis(string axisId)
        => GetAxis(GetAxisIndex(axisId));

    public float GetAxis(int index)
        => (uint)index < (uint)_axes.Length
            ? _axes[index]
            : 0f;

    public int GetMovement(string axisId)
        => GetMovement(GetAxisIndex(axisId));

    public int GetMovement(int index)
        => (uint)index < (uint)_movements.Length
            ? _movements[index]
            : 0;

    public int ConsumeMovement(string axisId)
        => ConsumeMovement(GetAxisIndex(axisId));

    public int ConsumeMovement(int index)
    {
        if ((uint)index >= (uint)_movements.Length)
            return 0;

        int movement = _movements[index];

        _movements[index] = 0;

        return movement;
    }

    internal EmulationPeripheralPreparedBinding GetBinding(int index)
        => _bindings[index];

    internal bool IsNegativePressed(int axisIndex)
        => IsPressed(_negativeIndices[axisIndex]);

    internal bool IsPositivePressed(int axisIndex)
        => IsPressed(_positiveIndices[axisIndex]);

    internal void SetInput(int index, float value)
        => _inputs[index] = value;

    internal void SetAxis(int index, float value)
        => _axes[index] = value;

    internal void AddMovement(int index, int value)
    {
        _movements[index] = (int)Math.Clamp(
            (long)_movements[index] + value,
            int.MinValue,
            int.MaxValue);
    }

    internal ref EmulationInputAxisState GetAxisState(int index)
        => ref _axisStates[index];

    internal void Reset()
    {
        Array.Clear(_inputs);
        Array.Clear(_axes);
        Array.Clear(_movements);
        Array.Clear(_axisStates);
    }
}

