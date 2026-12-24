namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private const int MonitorEnvelopeBits = 5;
    private const int MonitorEnvelopeMask = (1 << MonitorEnvelopeBits) - 1;
    private const int MainInterruptLowMask = 0xFF;
    private const int MainInterruptHighMask = 0x700;
    private const int InterruptSourceMask = MainInterruptLowMask | MainInterruptHighMask;
    private const int InterruptSourceCount = 11;
    private const int SharedInterruptLevelBit = 0x80;
    private const int RegisterRamSize = 0x1000;
}
