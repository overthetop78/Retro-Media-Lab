namespace RetroMediaLab.Emulation.Interfaces;

public interface IEmulationPeripheralProcessing
{
    IReadOnlyList<EmulationPeripheralResolvedPort> Resolve(
        EmulationPeripheralSettings settings);

    string CreateChildPortId(
        string parentPortId,
        string peripheralId,
        string localPortId);

    string? GetSelectedPeripheralId(
        EmulationPeripheralPort port,
        EmulationPeripheralConfiguration configuration);

    EmulationPeripheralBindings GetBindings(
        EmulationPeripheralConfiguration configuration,
        string portId,
        string peripheralId);

    string GetInputBinding(
        EmulationPeripheralBindings bindings,
        InputBindingDefinition definition);

    string? GetAxisBinding(
        EmulationPeripheralBindings bindings,
        EmulationPeripheralAxisDefinition definition);

    bool IsAxisInverted(
        EmulationPeripheralBindings bindings,
        EmulationPeripheralAxisDefinition definition);

    EmulationPeripheralPointerSettings? GetPointerSettings(
        EmulationPeripheralBindings bindings,
        EmulationPeripheralDefinition definition);

    EmulationPeripheralConfiguration SelectPeripheral(
        EmulationPeripheralConfiguration configuration,
        EmulationPeripheralPort port,
        string? peripheralId);

    EmulationPeripheralConfiguration SetBindings(
        EmulationPeripheralConfiguration configuration,
        string portId,
        string peripheralId,
        EmulationPeripheralBindings bindings);

    EmulationPeripheralConfiguration SetInputBinding(
        EmulationPeripheralConfiguration configuration,
        string portId,
        string peripheralId,
        InputBindingDefinition definition,
        string binding);

    EmulationPeripheralConfiguration SetAxisBinding(
        EmulationPeripheralConfiguration configuration,
        string portId,
        string peripheralId,
        EmulationPeripheralAxisDefinition definition,
        EmulationPeripheralAxisBinding binding);

    EmulationPeripheralConfiguration SetPointerSettings(
        EmulationPeripheralConfiguration configuration,
        string portId,
        EmulationPeripheralDefinition definition,
        EmulationPeripheralPointerSettings? settings);

    EmulationPeripheralConfiguration RestoreDefaults(
        EmulationPeripheralConfiguration configuration,
        string portId,
        string peripheralId);

    EmulationPeripheralAxisSource? ResolveAxisSource(
        string? source);

    float ReadAxis(
        EmulationPeripheralAxisSource? source,
        EmulationInputSnapshot snapshot);

    float ResolveAnalogValue(
        EmulationPeripheralAxisSource? source,
        bool negativePressed,
        bool positivePressed,
        bool inverted,
        EmulationInputSnapshot snapshot);

    int ReadSystemPointerMovement(
        string? source,
        EmulationInputSnapshot snapshot);

    int ScalePointerMovement(
        int movement,
        int sensitivityPercent,
        bool inverted,
        ref EmulationInputAxisState state);


    IReadOnlyList<EmulationPeripheralPreparedPort> Prepare(
        EmulationPeripheralSettings settings);


    EmulationPeripheralPreparedBinding CompileBinding(
        string? binding);

    float EvaluateBinding(
        EmulationPeripheralPreparedBinding binding,
        EmulationInputSnapshot snapshot);

    bool IsPressed(
        EmulationPeripheralPreparedBinding binding,
        EmulationInputSnapshot snapshot);

    EmulationPeripheralFrameState CreateFrameState(
        IReadOnlyList<EmulationPeripheralPreparedPort> prepared);

    void Project(
        EmulationPeripheralFrameState frame,
        EmulationInputSnapshot snapshot);

    void ResetFrameState(
        EmulationPeripheralFrameState frame);

    EmulationPeripheralFrameState UpdateFrameState(
        EmulationPeripheralFrameState current,
        IReadOnlyList<EmulationPeripheralPreparedPort> prepared);

    IReadOnlyList<EmulationPeripheralBindingConflict>
        ValidateBindings(
            EmulationPeripheralSettings settings,
            IReadOnlyCollection<string> reservedBindings,
            Func<string, string, bool> conflicts,
            Func<string, bool>? isReserved = null);
}

