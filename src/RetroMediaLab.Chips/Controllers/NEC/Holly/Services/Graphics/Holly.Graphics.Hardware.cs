namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    public void GraphicsConfigureHardware(HollyGraphicsHardware hardware) =>
        _graphicsModule.Hardware = hardware;
}
