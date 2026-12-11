namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed partial class HollyMapleDma
{
    private enum MaplePattern : uint
    {
        Start,
        SdckbOccupy = 2,
        Reset,
        SdckbOccupyCancel,
        Nop = 7
    }

}
