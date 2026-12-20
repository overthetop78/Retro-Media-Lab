namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    internal static HollyGraphicsHardware GraphicsHardware { get; private set; }

    public static void GraphicsConfigureHardware(HollyGraphicsHardware hardware) =>
        GraphicsHardware = hardware;
}
