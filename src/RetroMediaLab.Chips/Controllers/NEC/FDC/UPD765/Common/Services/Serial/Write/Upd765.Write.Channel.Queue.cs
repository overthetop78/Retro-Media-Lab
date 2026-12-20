using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>Registre série du 765 : WCLK est fourni par la carte, WDATA reste non
/// précompensé. Les demandes de présélection PS et leur décalage externe sont distincts.</summary>
internal sealed partial class Upd765WriteChannel
{

    internal bool TryQueue(byte value, Upd765WriteWordKind kind = Upd765WriteWordKind.Data)
    {
        if (_queued) return false;
        _queuedValue = value;
        _queuedKind = kind;
        _queued = true;
        return true;
    }

    private void LoadWord()
    {
        _queued = false;
        _cells = Upd765Constants.EncodedCellsPerByte;
        _word = EncodeWord(_queuedValue, _queuedKind, ref _previousData);
    }
}
