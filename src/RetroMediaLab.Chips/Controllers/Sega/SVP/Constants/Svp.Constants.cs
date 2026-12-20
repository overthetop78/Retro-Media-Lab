namespace RetroMediaLab.Chips.Controllers.Sega.SVP;

public sealed partial class Svp
{
    private const uint PmcHaveAddress = 1, PmcSet = 2, Hang = 0x1000, WaitPm0 = 0x2000,
        Wait30Fe06 = 0x4000, Wait30Fe08 = 0x8000, WaitMask = 0xf000;
    private const int InstructionRamBytes = 0x800;
    private const int DramBytes = 0x20000;
    private const int ProcessorStateBytes = 1280;
}
