namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants;

internal static partial class Sh7095Constants
{
    public const ushort UbcCmfca = 0x8000, UbcCmfpa = 0x4000, UbcEbbe = 0x2000, UbcUmd = 0x1000;
    public const ushort UbcPcba = 0x0400, UbcCmfcb = 0x0080, UbcCmfpb = 0x0040;
    public const ushort UbcSeq = 0x0010, UbcDbeb = 0x0008, UbcPcbb = 0x0004;
    public const ushort UbcFlags = 0xc0c0, UbcDefined = 0xf4dc;
    public const int UbBarA = 0x140, UbBamrA = 0x144, UbBbrA = 0x148;
    public const int UbBarB = 0x160, UbBamrB = 0x164, UbBbrB = 0x168;
    public const int UbBdrB = 0x170, UbBdmrB = 0x174, UbBrcr = 0x178;
}
