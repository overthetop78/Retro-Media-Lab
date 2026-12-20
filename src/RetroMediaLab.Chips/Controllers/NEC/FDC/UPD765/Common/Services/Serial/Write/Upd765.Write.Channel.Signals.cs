using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>Registre série du 765 : WCLK est fourni par la carte, WDATA reste non
/// précompensé. Les demandes de présélection PS et leur décalage externe sont distincts.</summary>
internal sealed partial class Upd765WriteChannel
{

    internal void SetGate(bool active)
    {
        if (active)
        {
            if (!_gate) unchecked { _generation++; }
            _gate = true;
            return;
        }

        uint generation = _generation;
        bool oldEnable = WriteEnable, oldData = WriteData;
        var oldPrecompensation = Precompensation;
        _gate = false;
        _cells = 0;
        _queued = _wordComplete = _outputPending = _fallPending = false;
        _previousData = _havePulse = false;
        _pulseDistance = 0;
        Precompensation = Upd765Precompensation.Normal;
        WriteEnable = WriteData = false;

        if (oldPrecompensation != Upd765Precompensation.Normal)
        {
            PrecompensationChanged?.Invoke(_halfClocks, Upd765Precompensation.Normal);
            if (generation != _generation) return;
        }
        if (oldEnable)
        {
            WriteEnableChanged?.Invoke(_halfClocks, false);
            if (generation != _generation) return;
        }
        if (oldData) WriteDataChanged?.Invoke(_halfClocks, false);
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
