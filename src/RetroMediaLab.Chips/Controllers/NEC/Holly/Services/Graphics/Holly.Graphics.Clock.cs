namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    public void GraphicsBindClock(IHollyClock clock, Func<ulong> readCycles) =>
        _graphicsModule.BindClock(clock, readCycles);
}
