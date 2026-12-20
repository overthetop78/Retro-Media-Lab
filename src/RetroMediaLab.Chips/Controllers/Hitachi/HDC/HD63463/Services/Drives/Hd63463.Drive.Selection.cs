using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Command = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Command;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private bool SelectDrive()
    {
        var selected = _parameters[Hd63463Constants.DriveParameter];
        if (selected is < 1 or > Hd63463Constants.UnitCount)
        {
            _selected = false;
            Finish(Hd63463Constants.NotReady);
            return false;
        }
        _unit = selected - 1;
        _selected = true;
        if (!_specified[_unit]) { Finish(Hd63463Constants.NotInitialized); return false; }
        _selectedImage = Image;
        if (_selectedImage is null) { Finish(Hd63463Constants.NotReady); return false; }
        if (_command != Command.CheckDrive && _seekDelays[_unit] > 0) { Finish(Hd63463Constants.InSeek); return false; }
        return true;
    }
}
