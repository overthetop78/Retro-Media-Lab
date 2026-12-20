using RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    private void RaiseGraphicsInterrupt(PvrInterrupt interrupt, bool secondary)
    {
        HollyInterruptId target = interrupt switch
        {
            PvrInterrupt.RenderDone => HollyInterruptId.RenderDone,
            PvrInterrupt.RenderDoneIsp => HollyInterruptId.RenderDoneIsp,
            PvrInterrupt.RenderDoneVd => HollyInterruptId.RenderDoneVd,
            PvrInterrupt.ScanInt1 => HollyInterruptId.ScanInt1,
            PvrInterrupt.ScanInt2 => HollyInterruptId.ScanInt2,
            PvrInterrupt.HBlank => HollyInterruptId.HBlank,
            PvrInterrupt.YuvDma => HollyInterruptId.YuvDma,
            PvrInterrupt.Opaque => HollyInterruptId.Opaque,
            PvrInterrupt.OpaqueMod => HollyInterruptId.OpaqueMod,
            PvrInterrupt.Trans => HollyInterruptId.Trans,
            PvrInterrupt.TransMod => HollyInterruptId.TransMod,
            PvrInterrupt.PunchThru => HollyInterruptId.PunchThru,
            PvrInterrupt.MatrNoMem => HollyInterruptId.MatrNoMem,
            _ => throw new ArgumentOutOfRangeException(nameof(interrupt))
        };
        ExternalInterruptChanged(target, true, secondary);
    }

    private void GraphicsVblankOutput()
    {
        MapleDma.VBlank();
        Host.NotifyGraphicsVblank();
    }
}
