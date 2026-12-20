using BbcVideoUlaConstants = RetroMediaLab.Chips.Video.Acorn.BbcMicro.VideoULA.Constants.BbcVideoUlaConstants;

namespace RetroMediaLab.Chips.Video.Acorn.BbcMicro.VideoULA.Services;

public sealed partial class BbcVideoUla
{
    private bool _displayEnabled;
    private bool _inverted;
    private int _teletextRgb;
    public bool DisplayEnabled { get => _displayEnabled; set { if (_displayEnabled == value) return; _displayEnabled = value; UpdateOutput(); } }
    public bool Inverted { get => _inverted; set { if (_inverted == value) return; _inverted = value; UpdateOutput(); } }
    public int TeletextRgb { get => _teletextRgb; set { value &= BbcVideoUlaConstants.ColourMask; if (_teletextRgb == value) return; _teletextRgb = value; if (_teletextSelected) UpdateOutput(); } }
    private int _rgb;
    public int Rgb => _rgb;
    public bool Red => (_rgb & BbcVideoUlaConstants.RedMask) != 0;
    public bool Green => (_rgb & BbcVideoUlaConstants.GreenMask) != 0;
    public bool Blue => (_rgb & BbcVideoUlaConstants.BlueMask) != 0;

    private void UpdateOutput()
    {
        var colour = _teletextSelected ? _teletextRgb : _displayEnabled ? _colours[_logical] : 0;
        if (_displayEnabled && (_cursorSegments & BbcVideoUlaConstants.FirstCursorSegment) != 0) colour ^= BbcVideoUlaConstants.ColourMask;
        if (_inverted) colour ^= BbcVideoUlaConstants.ColourMask;
        _rgb = colour;
    }
}
