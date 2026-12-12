namespace RetroMediaLab.Emulation.Services;

/// <summary>
/// Traitements communs des périphériques et de leur configuration.
/// </summary>
/// <remarks>
/// Le service ne possède aucun périphérique physique,
/// aucune configuration de machine et aucun état de session.
/// </remarks>
internal sealed class EmulationPeripheralProcessingService
    : IEmulationPeripheralProcessing
{
    public IReadOnlyList<EmulationPeripheralResolvedPort> Resolve(
        EmulationPeripheralSettings settings)
        => EmulationPeripheralTopologyFunctions.Resolve(settings);

    public string CreateChildPortId(
        string parentPortId,
        string peripheralId,
        string localPortId)
        => EmulationPeripheralTopologyFunctions.CreateChildPortId(
            parentPortId, peripheralId, localPortId);

    public string? GetSelectedPeripheralId(
        EmulationPeripheralPort port,
        EmulationPeripheralConfiguration configuration)
        => EmulationPeripheralConfigurationFunctions
            .GetSelectedPeripheralId(port, configuration);

    public EmulationPeripheralBindings GetBindings(
        EmulationPeripheralConfiguration configuration,
        string portId,
        string peripheralId)
        => EmulationPeripheralConfigurationFunctions.GetBindings(
            configuration, portId, peripheralId);

    public string GetInputBinding(
        EmulationPeripheralBindings bindings,
        InputBindingDefinition definition)
        => EmulationPeripheralConfigurationFunctions.GetInputBinding(
            bindings, definition);

    public string? GetAxisBinding(
        EmulationPeripheralBindings bindings,
        EmulationPeripheralAxisDefinition definition)
        => EmulationPeripheralConfigurationFunctions.GetAxisBinding(
            bindings, definition);

    public bool IsAxisInverted(
        EmulationPeripheralBindings bindings,
        EmulationPeripheralAxisDefinition definition)
        => EmulationPeripheralConfigurationFunctions.IsAxisInverted(
            bindings, definition);

    public EmulationPeripheralPointerSettings? GetPointerSettings(
        EmulationPeripheralBindings bindings,
        EmulationPeripheralDefinition definition)
        => EmulationPeripheralConfigurationFunctions.GetPointerSettings(
            bindings, definition);

    public EmulationPeripheralConfiguration SelectPeripheral(
        EmulationPeripheralConfiguration configuration,
        EmulationPeripheralPort port,
        string? peripheralId)
        => EmulationPeripheralConfigurationFunctions.SelectPeripheral(
            configuration, port, peripheralId);

    public EmulationPeripheralConfiguration SetBindings(
        EmulationPeripheralConfiguration configuration,
        string portId,
        string peripheralId,
        EmulationPeripheralBindings bindings)
        => EmulationPeripheralConfigurationFunctions.SetBindings(
            configuration, portId, peripheralId, bindings);

    public EmulationPeripheralConfiguration SetInputBinding(
        EmulationPeripheralConfiguration configuration,
        string portId,
        string peripheralId,
        InputBindingDefinition definition,
        string binding)
        => EmulationPeripheralConfigurationFunctions.SetInputBinding(
            configuration, portId, peripheralId, definition, binding);

    public EmulationPeripheralConfiguration SetAxisBinding(
        EmulationPeripheralConfiguration configuration,
        string portId,
        string peripheralId,
        EmulationPeripheralAxisDefinition definition,
        EmulationPeripheralAxisBinding binding)
        => EmulationPeripheralConfigurationFunctions.SetAxisBinding(
            configuration, portId, peripheralId, definition, binding);

    public EmulationPeripheralConfiguration SetPointerSettings(
        EmulationPeripheralConfiguration configuration,
        string portId,
        EmulationPeripheralDefinition definition,
        EmulationPeripheralPointerSettings? settings)
        => EmulationPeripheralConfigurationFunctions.SetPointerSettings(
            configuration, portId, definition, settings);

    public EmulationPeripheralConfiguration RestoreDefaults(
        EmulationPeripheralConfiguration configuration,
        string portId,
        string peripheralId)
        => EmulationPeripheralConfigurationFunctions.RestoreDefaults(
            configuration, portId, peripheralId);

    public EmulationPeripheralAxisSource? ResolveAxisSource(
        string? source)
        => EmulationPeripheralAxisFunctions.ResolveAxisSource(source);

    public float ReadAxis(
        EmulationPeripheralAxisSource? source,
        EmulationInputSnapshot snapshot)
        => EmulationPeripheralAxisFunctions.ReadAxis(
            source, snapshot);

    public float ResolveAnalogValue(
        EmulationPeripheralAxisSource? source,
        bool negativePressed,
        bool positivePressed,
        bool inverted,
        EmulationInputSnapshot snapshot)
        => EmulationPeripheralAxisFunctions.ResolveAnalogValue(
            source,
            negativePressed,
            positivePressed,
            inverted,
            snapshot);

    public int ReadSystemPointerMovement(
        string? source,
        EmulationInputSnapshot snapshot)
        => EmulationPeripheralPointerFunctions.ReadSystemPointerMovement(
            source, snapshot);

    public int ScalePointerMovement(
        int movement,
        int sensitivityPercent,
        bool inverted,
        ref EmulationInputAxisState state)
        => EmulationPeripheralPointerFunctions.ScaleMovement(
            movement,
            sensitivityPercent,
            inverted,
            ref state);


    public IReadOnlyList<EmulationPeripheralPreparedPort> Prepare(
        EmulationPeripheralSettings settings)
        => EmulationPeripheralPreparationFunctions.Prepare(settings);


    public EmulationPeripheralPreparedBinding CompileBinding(
        string? binding)
        => EmulationPeripheralBindingFunctions.Compile(binding);

    public float EvaluateBinding(
        EmulationPeripheralPreparedBinding binding,
        EmulationInputSnapshot snapshot)
        => EmulationPeripheralEvaluationFunctions.EvaluateBinding(
            binding,
            snapshot);

    public bool IsPressed(
        EmulationPeripheralPreparedBinding binding,
        EmulationInputSnapshot snapshot)
        => EmulationPeripheralEvaluationFunctions.IsPressed(
            binding,
            snapshot);

    public EmulationPeripheralFrameState CreateFrameState(
        IReadOnlyList<EmulationPeripheralPreparedPort> prepared)
        => new(prepared);

    public void Project(
        EmulationPeripheralFrameState frame,
        EmulationInputSnapshot snapshot)
        => EmulationPeripheralProjectionFunctions.Project(
            frame,
            snapshot);

    public void ResetFrameState(
        EmulationPeripheralFrameState frame)
        => frame.Reset();

    public EmulationPeripheralFrameState UpdateFrameState(
        EmulationPeripheralFrameState current,
        IReadOnlyList<EmulationPeripheralPreparedPort> prepared)
        => new(prepared, current);

    public IReadOnlyList<EmulationPeripheralBindingConflict>
        ValidateBindings(
            EmulationPeripheralSettings settings,
            IReadOnlyCollection<string> reservedBindings,
            Func<string, string, bool> conflicts,
            Func<string, bool>? isReserved = null)
        => EmulationPeripheralBindingConflictFunctions.Validate(
            settings,
            reservedBindings,
            conflicts,
            isReserved);
}

