using RetroMediaLab.Chips.Controllers.Sega.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public abstract unsafe partial class MapleBase
{
    protected const uint MaximumFrameBytes =
        HollyMapleDma.DmaOutputWordCount * sizeof(uint);

    protected const uint MaximumPayloadBytes =
        MaximumFrameBytes - sizeof(uint);

}
