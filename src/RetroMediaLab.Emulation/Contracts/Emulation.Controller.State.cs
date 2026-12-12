namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationControllerState(uint Buttons, short LeftX, short LeftY, short RightX, short RightY, short LeftTrigger, short RightTrigger)
{
    public string DeviceId { get; init; } = string.Empty;
    public IReadOnlyList<string> AlternateDeviceIds { get; init; } = [];
    public EmulationControllerControls Controls { get; init; } = EmulationControllerControls.Empty;
    /// <summary>Commandes de pointage émulées déjà résolues pour ce port, indépendantes du type de source physique.</summary>
    public EmulationPointerState? Pointer { get; init; }

    public static EmulationControllerState Empty { get; } = new(0, 0, 0, 0, 0, 0, 0);
}
