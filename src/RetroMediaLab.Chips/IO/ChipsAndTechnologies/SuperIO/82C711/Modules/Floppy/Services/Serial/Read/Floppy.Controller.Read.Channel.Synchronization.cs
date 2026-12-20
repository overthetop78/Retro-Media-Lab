using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>Réception RDATA/WINDOW. Le PLL est externe au µPD765 ; aucune rotation
/// ni récupération d'horloge hôte n'est inventée ici. NEC accepte les deux polarités de WINDOW.</summary>
internal sealed partial class FloppyControllerReadChannel
{

    private void Synchronize(byte value, FloppyControllerReadWordKind kind)
    {
        var consecutive = _aligned && _cells == FloppyConstants.EncodedCellsPerByte - 1;
        _aligned = true;
        _cells = 0;
        _previousData = (value & FloppyConstants.LowBit) != 0;
        _a1Run = kind == FloppyControllerReadWordKind.SyncA1 ? (consecutive ? Math.Min(FloppyConstants.MfmSyncWords, _a1Run + 1) : 1) : 0;
        _c2Run = kind == FloppyControllerReadWordKind.SyncC2 ? (consecutive ? Math.Min(FloppyConstants.MfmSyncWords, _c2Run + 1) : 1) : 0;
        ByteReceived?.Invoke(value, kind, true);
    }
}
