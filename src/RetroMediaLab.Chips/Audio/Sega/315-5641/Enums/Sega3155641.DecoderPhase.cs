namespace RetroMediaLab.Chips.Audio.Sega.Chip3155641;

public sealed partial class Sega3155641
{
    private enum DecoderPhase
    {
        Start = 1,
        Header = 2,
        CountHeader = 3
    }
}
