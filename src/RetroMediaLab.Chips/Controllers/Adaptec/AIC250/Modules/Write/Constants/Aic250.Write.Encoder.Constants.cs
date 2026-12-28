using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Write.Constants;

/// <summary>Sortie MFM numérique de l'ENDEC AIC-250, fiche constructeur page 5.</summary>
internal static class Aic250WriteEncoderConstants
{
    internal const int StateVersion = 1;
    public const int DelayBits = 3;
    public const int CellsPerBit = Aic250MfmConstants.CellsPerBit;
    public const int DelayCells = DelayBits * CellsPerBit;
    public const int ClockCellShift = 1;
    public const byte PairMask = 3;
    public const uint DelayMask = (1u << DelayCells) - 1;
}
