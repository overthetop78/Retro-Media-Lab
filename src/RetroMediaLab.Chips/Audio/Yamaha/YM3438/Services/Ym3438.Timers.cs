
namespace RetroMediaLab.Chips.Audio.Yamaha.YM3438;

public sealed partial class Ym3438
{
    public uint ReadIrqPin() => OPN2_ReadIRQPin(_state);
}
