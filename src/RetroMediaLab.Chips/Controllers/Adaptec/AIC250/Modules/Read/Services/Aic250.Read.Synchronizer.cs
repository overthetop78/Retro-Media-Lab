using Aic250ReadConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Constants.Aic250ReadConstants;
using Aic250MfmConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants.Aic250MfmConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Services;

/// <summary>Qualification numérique du préambule et latch AMD de l'AIC-250.</summary>
internal sealed partial class Aic250ReadSynchronizer
{
    public void Reset()
    {
        shift = 0;
        alternatingCells = count = oscillatorCells = 0;
        previousCell = clockCell = acquired = found = false;
    }

    public bool ClockCell(bool cell, bool readGate)
    {
        if (!readGate) { Reset(); return false; }
        if (found) return false;
        shift = (ushort)((shift << 1) | (cell ? 1 : 0));
        if (oscillatorCells != 0)
        {
            oscillatorCells--;
            return false;
        }
        if (!acquired)
        {
            alternatingCells = cell != previousCell ? alternatingCells + 1 : 1;
            previousCell = cell;
            if (!cell && alternatingCells >= Aic250ReadConstants.AcquisitionCells)
            {
                acquired = true;
                count = Aic250ReadConstants.AcquisitionBits;
                clockCell = false;
            }
            return false;
        }
        clockCell = !clockCell;
        if (clockCell) return false;
        if (count < Aic250ReadConstants.AddressSearchBits && cell)
        {
            acquired = false;
            alternatingCells = 1;
            previousCell = cell;
            return false;
        }
        count++;
        if (count >= Aic250ReadConstants.AddressSearchBits && shift == Aic250MfmConstants.MissingClockA1)
        {
            found = true;
            return true;
        }
        if (count == Aic250ReadConstants.SearchLimitBits)
        {
            acquired = false;
            alternatingCells = 0;
            oscillatorCells = Aic250ReadConstants.OscillatorBits * Aic250MfmConstants.CellsPerBit;
        }
        return false;
    }
}
