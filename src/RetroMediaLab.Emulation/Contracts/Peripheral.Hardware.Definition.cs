using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Emulation.Contracts;

public sealed record PeripheralHardwareDefinition(
    string Id,
    string Name,
    string Manufacturer,
    PeripheralHardwareCategory Category)
{
    public PeripheralName? DisplayName
        { get; init; }

    public string? HardwareReference { get; init; }

    public string? Revision { get; init; }

    public string? LayoutId { get; init; }

    public string? SvgResourcePath { get; init; }

    public bool IsIntegrated { get; init; }

    public IReadOnlyList<PeripheralHardwareCategory>
        AdditionalCategories { get; init; } = [];

    public IReadOnlyList<PeripheralMachineAssociation>
        AssociatedMachines { get; init; } = [];

    public IReadOnlyList<PeripheralHardwareIdentity>
        Identities { get; init; } = [];

    public IReadOnlyList<PeripheralControlDefinition>
        Controls { get; init; } = [];

    public IReadOnlyList<PeripheralHardwareOutput>
        Outputs { get; init; } = [];

    public IReadOnlyList<PeripheralHardwareConnector>
        Connectors { get; init; } = [];

    public bool ControlsDocumented { get; init; }

    public bool OutputsDocumented { get; init; }

    public bool ConnectorsDocumented { get; init; }

    public int ButtonCount => CountControls(
        PeripheralControlKind.Button);

    public int KeyCount => CountControls(
        PeripheralControlKind.Key);

    public int AxisCount => CountControls(
        PeripheralControlKind.Axis);

    public int SwitchCount => CountControls(
        PeripheralControlKind.Switch);

    public int MotorCount => CountOutputs(
        PeripheralOutputKind.VibrationMotor);

    public int ControlCount => Controls.Count;

    public int OutputCount => Outputs.Count;

    public int ConnectorCount => Connectors.Count;

    public PeripheralName EffectiveDisplayName =>
        DisplayName ?? new PeripheralName(Name);

    public int CountControls(
        PeripheralControlKind kind)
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
        PeripheralOutputKind kind)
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
