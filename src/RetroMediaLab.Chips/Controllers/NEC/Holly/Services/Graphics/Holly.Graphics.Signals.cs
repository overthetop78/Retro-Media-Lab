using System.IO;
using RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    public static void GraphicsBindSignals(
        Action<PvrInterrupt, bool>? interrupt,
        Action? inputLatch,
        Action? vblankOut) => PvrRuntime.BindSignals(interrupt, inputLatch, vblankOut);
}
