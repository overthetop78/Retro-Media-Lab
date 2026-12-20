using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Interfaces;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
public abstract partial class Upd765 : IUpd765
{

    private void SetRequest(bool request)
    {
        var callback = DataRequestChanged;
        if (callback == null)
        {
            _request = request;
            if (request) _dmaSuppressed = _dmaAcknowledged;
            UpdateInterrupt();
            return;
        }

        bool previous = Drq;
        _request = request;
        if (request) _dmaSuppressed = _dmaAcknowledged;
        bool current = Drq;
        if (previous != current)
        {
            uint generation = _generation;
            callback(current);
            if (generation != _generation) return;
        }
        UpdateInterrupt();
    }

    private void AcknowledgeDma()
    {
        var callback = DataRequestChanged;
        if (callback == null)
        {
            _dmaSuppressed = true;
            _stickyDrq = false;
            return;
        }
        bool previous = Drq;
        _dmaSuppressed = true;
        _stickyDrq = false;
        bool current = Drq;
        if (previous != current) callback(current);
    }
}
