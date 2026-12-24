namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Accurate
    {
        private static readonly ushort[] SourceBitXorTable = [0x0000, 0x7FFF, 0x8000, 0xFFFF];
    }
}
