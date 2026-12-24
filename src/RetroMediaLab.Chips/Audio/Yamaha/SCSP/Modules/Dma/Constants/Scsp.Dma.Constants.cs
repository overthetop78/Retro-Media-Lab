namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private const int DmaExecute = 0x10;
    private const int DmaRegistersToRam = 0x20;
    private const int DmaGate = 0x40;
    private const int DmaInterrupt = 0x10;
}
