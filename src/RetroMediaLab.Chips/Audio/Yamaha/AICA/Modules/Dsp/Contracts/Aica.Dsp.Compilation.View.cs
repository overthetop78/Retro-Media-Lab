namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed unsafe partial class AicaDsp
{
    private sealed partial class PortableFrontend
    {
        private readonly record struct View(BorrowedMemory Storage, bool Word);
    }
}
