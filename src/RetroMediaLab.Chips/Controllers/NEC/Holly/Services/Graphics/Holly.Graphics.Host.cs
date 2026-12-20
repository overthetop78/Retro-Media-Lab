namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    private static HollyGraphicsHostInputs? _graphicsHostInputs;

    public static void GraphicsBindHostInputs(HollyGraphicsHostInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(inputs.FastForward);
        ArgumentNullException.ThrowIfNull(inputs.ContentGameId);
        ArgumentNullException.ThrowIfNull(inputs.ContentPath);
        ArgumentNullException.ThrowIfNull(inputs.WritableDataPath);
        ArgumentNullException.ThrowIfNull(inputs.Translate);
        ArgumentNullException.ThrowIfNull(inputs.EnterHostFloatingPointMode);
        ArgumentNullException.ThrowIfNull(inputs.RestoreGuestFloatingPointMode);
        _graphicsHostInputs = inputs;
    }

    internal static HollyGraphicsHostInputs GraphicsHostInputs => _graphicsHostInputs
        ?? throw new InvalidOperationException(HollyGraphicsConstants.HostInputsMissing);
}
