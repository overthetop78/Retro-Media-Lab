using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralHardwareDefinition(
    string Id,
    string Name,
    string Manufacturer,
    EmulationControllerCategory Category)
{
    public EmulationPeripheralName? DisplayName
        { get; init; }

    public string? HardwareReference { get; init; }

    public string? Revision { get; init; }

    public string? LayoutId { get; init; }

    public string? SvgResourcePath { get; init; }

    public bool IsIntegrated { get; init; }

    public IReadOnlyList<EmulationControllerCategory>
        AdditionalCategories { get; init; } = [];

    public IReadOnlyList<EmulationPeripheralMachineAssociation>
        AssociatedMachines { get; init; } = [];

    public IReadOnlyList<EmulationPeripheralHardwareIdentity>
        Identities { get; init; } = [];

    public IReadOnlyList<EmulationPeripheralControlDefinition>
        Controls { get; init; } = [];

    public IReadOnlyList<EmulationPeripheralHardwareOutput>
        Outputs { get; init; } = [];

    public IReadOnlyList<EmulationPeripheralHardwareConnector>
        Connectors { get; init; } = [];

    public bool ControlsDocumented { get; init; }

    public bool OutputsDocumented { get; init; }

    public bool ConnectorsDocumented { get; init; }

    public int ButtonCount => CountControls(
        EmulationPeripheralControlKind.Button);

    public int KeyCount => CountControls(
        EmulationPeripheralControlKind.Key);

    public int AxisCount => CountControls(
        EmulationPeripheralControlKind.Axis);

    public int SwitchCount => CountControls(
        EmulationPeripheralControlKind.Switch);

    public int MotorCount => CountOutputs(
        EmulationPeripheralOutputKind.VibrationMotor);

    public int ControlCount => Controls.Count;

    public int OutputCount => Outputs.Count;

    public int ConnectorCount => Connectors.Count;

    public EmulationPeripheralName EffectiveDisplayName =>
        DisplayName ?? new EmulationPeripheralName(Name);

    public int CountControls(
        EmulationPeripheralControlKind kind)
    {
        int count = 0;

        for (int index = 0;
             index < Controls.Count;
             index++)
        {
            if (Controls[index].Kind == kind)
                count++;
        }

        return count;
    }

    public int CountOutputs(
        EmulationPeripheralOutputKind kind)
    {
        int count = 0;

        for (int index = 0;
             index < Outputs.Count;
             index++)
        {
            if (Outputs[index].Kind == kind)
                count++;
        }

        return count;
    }
}
