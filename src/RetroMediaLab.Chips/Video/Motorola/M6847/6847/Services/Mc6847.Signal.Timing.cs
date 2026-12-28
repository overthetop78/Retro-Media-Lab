using Mc6847Constants = RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Constants.Mc6847Constants;

namespace RetroMediaLab.Chips.Video.Motorola.M6847.Chip6847.Services;

/// <summary>Séquence numérique non entrelacée ; origine au FS montant, fronts électriques idéaux.</summary>
internal sealed partial class Mc6847Timing
{
    private bool _clock;
    private bool _graphics;
    private bool _presetLine;

    internal int HalfClock { get; private set; }
    internal int Scanline { get; private set; }
    internal long Field { get; private set; }
    internal int CharacterRow { get; private set; }
    internal bool Clock => _clock;
    internal bool HorizontalSync => HalfClock >= Mc6847Constants.HorizontalSyncEnd;
    internal bool FieldSync => Scanline < Mc6847Constants.FieldSyncStart;
    internal bool ActiveLine => Scanline >= Mc6847Constants.ActiveLineStart && Scanline < Mc6847Constants.ActiveLineEnd;
    internal bool Active => ActiveLine && HalfClock >= Mc6847Constants.ActiveHalfClockStart && HalfClock < Mc6847Constants.ActiveHalfClockEnd;
    internal bool RowPreset => _graphics || !_presetLine || HalfClock < Mc6847Constants.RowPresetStart || HalfClock >= Mc6847Constants.RowPresetEnd;
    internal bool Graphics
    {
        get => _graphics;
        set
        {
            if (_graphics && !value)
            {
                CharacterRow = 0;
                _presetLine = false;
            }
            _graphics = value;
        }
    }

    /// <summary>Initialisation logicielle déterministe ; le circuit ne possède pas de broche RESET.</summary>
    internal void Reset()
    {
        _clock = _graphics = _presetLine = false;
        HalfClock = Scanline = CharacterRow = 0;
        Field = 0;
    }

    internal void SetClock(bool level)
    {
        if (_clock == level) return;
        _clock = level;
        AdvanceHalfClock();
    }

    // Le propriétaire a borné strictement avant toute frontière de ligne/sortie.
    internal void AdvanceStableHalfClocks(int count)
    {
        HalfClock += count;
        if ((count & 1) != 0) _clock = !_clock;
    }

    private void AdvanceHalfClock()
    {
        if (++HalfClock < Mc6847Constants.HalfClocksPerLine) return;
        HalfClock = 0;
        var previousActive = ActiveLine;
        if (++Scanline == Mc6847Constants.LinesPerField)
        {
            Scanline = 0;
            Field++;
        }
        _presetLine = false;
        if (Scanline == Mc6847Constants.ActiveLineStart)
        {
            CharacterRow = 0;
        }
        else if (previousActive)
        {
            if (++CharacterRow == Mc6847Constants.CharacterHeight)
            {
                CharacterRow = 0;
                _presetLine = true;
            }
        }
    }
}
