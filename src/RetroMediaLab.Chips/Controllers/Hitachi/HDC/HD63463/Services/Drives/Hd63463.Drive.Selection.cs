using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Command = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Command;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private bool SelectDrive()
    {
        var selected = _parameters[C.DriveParameter];
        if (selected is < 1 or > C.UnitCount)
        {
            _selected = false;
            Finish(C.NotReady);
            return false;
        }
        _unit = selected - 1;
        _selected = true;
        if (!_specified[_unit]) { Finish(C.NotInitialized); return false; }
        _selectedImage = Image;
        if (_selectedImage is null) { Finish(C.NotReady); return false; }
        if (_command != Command.CheckDrive && _seekDelays[_unit] > 0) { Finish(C.InSeek); return false; }
        return true;
    }
}
