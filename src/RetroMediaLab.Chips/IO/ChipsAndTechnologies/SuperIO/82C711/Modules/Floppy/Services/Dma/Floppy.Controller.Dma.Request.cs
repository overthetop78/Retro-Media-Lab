using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Interfaces;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>NEC 765 command processor and serial channels. No medium, rotation or physical head position is owned here.</summary>
internal sealed partial class FloppyController : IFloppyController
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
