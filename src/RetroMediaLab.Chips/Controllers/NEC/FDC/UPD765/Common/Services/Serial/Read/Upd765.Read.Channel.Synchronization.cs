using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>Réception RDATA/WINDOW. Le PLL est externe au µPD765 ; aucune rotation
/// ni récupération d'horloge hôte n'est inventée ici. NEC accepte les deux polarités de WINDOW.</summary>
internal sealed partial class Upd765ReadChannel
{

    private void Synchronize(byte value, Upd765ReadWordKind kind)
    {
        var consecutive = _aligned && _cells == Upd765Constants.EncodedCellsPerByte - 1;
        _aligned = true;
        _cells = 0;
        _previousData = (value & Upd765Constants.LowBit) != 0;
        _a1Run = kind == Upd765ReadWordKind.SyncA1 ? (consecutive ? Math.Min(Upd765Constants.MfmSyncWords, _a1Run + 1) : 1) : 0;
        _c2Run = kind == Upd765ReadWordKind.SyncC2 ? (consecutive ? Math.Min(Upd765Constants.MfmSyncWords, _c2Run + 1) : 1) : 0;
        ByteReceived?.Invoke(value, kind, true);
    }
}
