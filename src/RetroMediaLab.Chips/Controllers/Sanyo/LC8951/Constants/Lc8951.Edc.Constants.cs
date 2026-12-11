namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private const uint EdcPolynomial = 0xd8018001;
    private const int EdcTableSize = 256;
    private const int EdcValueSize = sizeof(uint);
    private const uint ByteBitMaskEdc = 0xff;
    private const int Mode1EdcOffset = 2064;
    private const int Mode2Form1EdcOffset = 2072;
    private const int Mode2Form2EdcOffset = 2348;
    private const int Mode2EdcStart = 16;
}
