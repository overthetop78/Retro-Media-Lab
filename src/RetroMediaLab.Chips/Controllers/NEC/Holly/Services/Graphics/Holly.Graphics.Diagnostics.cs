namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    public void GraphicsBindDiagnostics(Action<bool, string, string, string, int> verify,
        Action<string, string, string, int> fail) => _graphicsModule.BindDiagnostics(verify, fail);
}
