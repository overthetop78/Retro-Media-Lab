using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

/// <summary>Registre série du 765 : WCLK est fourni par la carte, WDATA reste non
/// précompensé. Les demandes de présélection PS et leur décalage externe sont distincts.</summary>
internal sealed partial class FloppyControllerWriteChannel
{

    internal bool TryQueue(byte value, FloppyControllerWriteWordKind kind = FloppyControllerWriteWordKind.Data)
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
        _cells = FloppyConstants.EncodedCellsPerByte;
        _word = EncodeWord(_queuedValue, _queuedKind, ref _previousData);
    }
}
