namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private const int EccFieldSize = 256;
    private const int EccFieldOrder = 255;
    private const int EccPrimitivePolynomial = 0x11d;
    private const byte EccGenerator = 2;
    private const int EccExponentCopies = 2;
    private const int EccParitySymbols = 2;
    private const int EccPMajorCount = 86;
    private const int EccPMinorCount = 24;
    private const int EccPMajorMultiplier = 2;
    private const int EccPMinorIncrement = 86;
    private const int EccQMajorCount = 52;
    private const int EccQMinorCount = 43;
    private const int EccQMajorMultiplier = 86;
    private const int EccQMinorIncrement = 88;
    private const int EccDataOffset = 12;
    private const int EccPOffset = 2076;
    private const int EccQOffset = 2248;
    private const int EccPCodewordSize = EccPMinorCount + EccParitySymbols;
    private const int EccQCodewordSize = EccQMinorCount + EccParitySymbols;
    private const int EccPhaseCount = 8;
    private const int EccErasurePhaseMask = 4;
    private const int EccPPhaseMask = 2;
    private const int EccPlaneMask = 1;
}
