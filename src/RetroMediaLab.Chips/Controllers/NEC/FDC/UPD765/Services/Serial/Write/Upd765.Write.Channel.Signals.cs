using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Enums;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Services;

/// <summary>Registre série du 765 : WCLK est fourni par la carte, WDATA reste non
/// précompensé. Les demandes de présélection PS et leur décalage externe sont distincts.</summary>
internal sealed partial class Upd765WriteChannel
{

    internal void SetGate(bool active)
    {
        _gate = active;
        if (active) return;
        _cells = 0;
        _queued = _wordComplete = _outputPending = _fallPending = false;
        _previousData = _havePulse = false;
        _pulseDistance = 0;
        SetPrecompensation(Upd765Precompensation.Normal);
        SetWriteEnable(false);
        SetWriteData(false);
    }

    private void SetWriteData(bool active)
    {
        if (WriteData == active) return;
        WriteData = active;
        WriteDataChanged?.Invoke(_halfClocks, active);
    }

    private void SetWriteEnable(bool active)
    {
        if (WriteEnable == active) return;
        WriteEnable = active;
        WriteEnableChanged?.Invoke(_halfClocks, active);
    }
}
