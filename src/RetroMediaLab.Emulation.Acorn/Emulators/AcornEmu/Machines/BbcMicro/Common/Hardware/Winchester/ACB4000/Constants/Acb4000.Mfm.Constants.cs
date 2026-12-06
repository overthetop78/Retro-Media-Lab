using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants;

/// <summary>Cellules horloge/données du canal MFM de la carte.</summary>
public static class Acb4000MfmConstants
{
    public const int FirstClockCell = Aic250MfmConstants.CellsPerByte - 1;
    public const int FirstDataCell = Aic250MfmConstants.CellsPerByte - 2;
    public const byte FirstDataBit = 0x80;
    internal const int DataCellsMask = 0x5555;
    internal const int ClockCellsMask = 0xaaaa;
    internal const int PreviousDataClockMask = 0x8000;
    internal const int PackedPairsMask = 0x3333;
    internal const int PackedNibblesMask = 0x0f0f;
    internal const int ByteMask = 0xff;
    internal const int NibbleBits = Aic250MfmConstants.BitsPerByte / Aic250MfmConstants.CellsPerBit;
}
