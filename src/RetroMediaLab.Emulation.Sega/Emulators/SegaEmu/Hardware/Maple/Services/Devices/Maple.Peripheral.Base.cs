using RetroMediaLab.Chips.Controllers.Sega.Maple;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public abstract unsafe partial class MaplePeripheralBase : MapleBase
{
    internal MapleConfigMap Config = null!;

    protected override void PrepareSetup() => Config = new MapleConfigMap(this);

    public override void Dispose()
    {
        Config = null!;
        base.Dispose();
    }
}
