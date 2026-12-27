using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Constants;

/// <summary>Acquisition, recherche de marque et retard du module de lecture AIC-250.</summary>
internal static class Aic250ReadConstants
{
    internal const int AcquisitionBits = 16;
    internal const int AddressSearchBits = 64;
    internal const int SearchLimitBits = 128;
    internal const int OscillatorBits = 32;
    internal const int AcquisitionCells = AcquisitionBits * Aic250MfmConstants.CellsPerBit;
    internal const int ReadDelayBits = 4;
    internal const int ReadDelayCells = ReadDelayBits * Aic250MfmConstants.CellsPerBit;
    internal const uint ReadDelayOutputMask = 1u << (ReadDelayCells - 1);
}
