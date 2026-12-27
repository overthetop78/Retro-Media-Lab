using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    public void MediaChanged(int unit)
    {
        CheckedUnit(unit);
        var image = _disk(unit);
        var replaced = unit == _unit && !ReferenceEquals(_selectedImage, image);
        if (replaced)
        {
            _selectedImage = image;
            _recordTrackSectors = null;
            _identifierTrackSectors = null;
        }
        var seekReplaced = _seekDelays[unit] > 0 && !ReferenceEquals(_seekImages[unit], image);
        if (image is not null && !seekReplaced)
        {
            if (replaced && _selected && Busy) Finish(Hd63463Constants.NotReady);
            return;
        }
        _validUnits &= (byte)~UnitBit(unit);
        _completedSeeks &= (byte)~UnitBit(unit);
        _seekDelays[unit] = 0;
        _seekImages[unit] = null;
        if (_polling && _specified[unit]) EndPolling(unit, Hd63463Constants.NotReady);
        else if (_selected && _unit == unit && Busy) Finish(Hd63463Constants.NotReady);
    }
}
