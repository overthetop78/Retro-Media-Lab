using BbcVideoUlaConstants = RetroMediaLab.Chips.Video.Acorn.BbcMicro.VideoULA.Constants.BbcVideoUlaConstants;

namespace RetroMediaLab.Chips.Video.Acorn.BbcMicro.VideoULA.Services;

public sealed partial class BbcVideoUla
{
    private static readonly byte[] PackedLogicalPixels = CreatePackedLogicalPixels();
    private bool _masterClock;
    private int _phase;
    private int _shift;
    private int _logical;
    private int _cursorSegments;
    public bool Clock8 => (_phase & BbcVideoUlaConstants.Clock8Mask) != 0;
    public bool Clock4 => (_phase & BbcVideoUlaConstants.Clock4Mask) != 0;
    public bool Clock2 => (_phase & BbcVideoUlaConstants.Clock2Mask) != 0;
    public bool Clock1 => (_phase & BbcVideoUlaConstants.Clock1Mask) != 0;
    public bool CrtcClock => (_phase & (_fastCrtc ? BbcVideoUlaConstants.Clock2Mask : BbcVideoUlaConstants.Clock1Mask)) != 0;
    public bool CursorActive => (_cursorSegments & BbcVideoUlaConstants.FirstCursorSegment) != 0;

    /// <summary>Entrée 16 MHz : seuls ses fronts montants avancent les diviseurs.
    /// La phase zéro est l'origine numérique commune du chargement et des pixels.</summary>
    public void SetMasterClock(bool level)
    {
        if (_masterClock == level) return;
        _masterClock = level;
        if (!level) return;
        AdvanceMasterClock();
    }

    // La carte utilise ce chemin lorsque son horloge est déjà une suite de périodes complètes.
    internal void AdvanceMasterClock()
    {
        var previousCursor = _cursorSegments & BbcVideoUlaConstants.FirstCursorSegment;
        var previousLogical = _logical;
        if ((_phase & _characterPeriodMask) == 0)
        {
            LoadCharacter();
        }
        if ((_phase & (_pixelPeriod - 1)) == 0)
        {
            // Les quatre prises physiques restent actives dans tous les modes.
            // L'insertion de 1 explique les couleurs supplémentaires des modes atypiques.
            ShiftPixel();
        }
        _phase = (_phase + 1) & BbcVideoUlaConstants.ClockPhaseMask;
        if (previousLogical != _logical || previousCursor != (_cursorSegments & BbcVideoUlaConstants.FirstCursorSegment)) UpdateOutput();
    }

    private void LoadCharacter()
    {
        _shift = _data;
        _cursorSegments >>= 1;
        if (_cursor) _cursorSegments = _cursorPattern;
    }

    private void ShiftPixel()
    {
        _logical = BbcVideoUlaConstants.GetColourTap(_shift);
        _shift = ((_shift << 1) | BbcVideoUlaConstants.ShiftInputBit) & BbcVideoUlaConstants.ShiftDataMask;
    }

    /// <summary>Périodes maître complètes, sans dépendance à la cadence ou aux autres circuits de la carte.</summary>
    public uint ClockMasterPeriods(uint inputRgb)
    {
        uint result = 0;
        if ((_phase & (BbcVideoUlaConstants.PackedMasterPeriods - 1)) != 0)
        {
            for (var dot = 0; dot < BbcVideoUlaConstants.PackedMasterPeriods; dot++)
            {
                TeletextRgb = (int)(inputRgb >> (dot * BbcVideoUlaConstants.ColourBits)) & BbcVideoUlaConstants.ColourMask;
                AdvanceMasterClock();
                result |= (uint)_rgb << (dot * BbcVideoUlaConstants.ColourBits);
            }
            return result;
        }
        if ((_phase & _characterPeriodMask) == 0) LoadCharacter();
        var xor = _inverted ? BbcVideoUlaConstants.ColourMask : 0;
        if (_displayEnabled && (_cursorSegments & BbcVideoUlaConstants.FirstCursorSegment) != 0) xor ^= BbcVideoUlaConstants.ColourMask;
        var entry = _packedPatternBase + _shift;
        var pattern = entry * BbcVideoUlaConstants.PackedMasterPeriods;
        if (_teletextSelected) result = inputRgb & BbcVideoUlaConstants.PackedPixelMask;
        else if (_displayEnabled) result = ResolvePackedColours(entry, pattern);
        result ^= (uint)xor * BbcVideoUlaConstants.RepeatedPackedColour;
        _logical = PackedLogicalPixels[pattern + BbcVideoUlaConstants.PackedMasterPeriods - 1];
        _shift = ((_shift << _packedShifts) | _packedFill) & BbcVideoUlaConstants.ShiftDataMask;
        _phase = (_phase + BbcVideoUlaConstants.PackedMasterPeriods) & BbcVideoUlaConstants.ClockPhaseMask;
        _teletextRgb = (int)(inputRgb >> BbcVideoUlaConstants.LastPackedPixelShift) & BbcVideoUlaConstants.ColourMask;
        _rgb = (int)(result >> BbcVideoUlaConstants.LastPackedPixelShift) & BbcVideoUlaConstants.ColourMask;
        return result;
    }

    private uint ResolvePackedColours(int entry, int pattern)
    {
        var cached = _packedColours[entry];
        if ((uint)(cached >> BbcVideoUlaConstants.PaletteRevisionShift) == _paletteRevision) return (uint)cached;
        uint colours = 0;
        for (var dot = 0; dot < BbcVideoUlaConstants.PackedMasterPeriods; dot++)
            colours |= (uint)_colours[PackedLogicalPixels[pattern + dot]] << (dot * BbcVideoUlaConstants.ColourBits);
        _packedColours[entry] = ((ulong)_paletteRevision << BbcVideoUlaConstants.PaletteRevisionShift) | colours;
        return colours;
    }

    private static byte[] CreatePackedLogicalPixels()
    {
        var values = new byte[(BbcVideoUlaConstants.PixelRateMask + 1) * (BbcVideoUlaConstants.ShiftDataMask + 1) * BbcVideoUlaConstants.PackedMasterPeriods];
        for (var mode = 0; mode <= BbcVideoUlaConstants.PixelRateMask; mode++)
        for (var data = 0; data <= BbcVideoUlaConstants.ShiftDataMask; data++)
        {
            var hold = BbcVideoUlaConstants.FastCharacterPeriod >> mode;
            var shift = data;
            var logical = 0;
            var start = (mode * (BbcVideoUlaConstants.ShiftDataMask + 1) + data) * BbcVideoUlaConstants.PackedMasterPeriods;
            for (var dot = 0; dot < BbcVideoUlaConstants.PackedMasterPeriods; dot++)
            {
                if ((dot & (hold - 1)) == 0)
                {
                    logical = BbcVideoUlaConstants.GetColourTap(shift);
                    shift = ((shift << 1) | BbcVideoUlaConstants.ShiftInputBit) & BbcVideoUlaConstants.ShiftDataMask;
                }
                values[start + dot] = (byte)logical;
            }
        }
        return values;
    }
}
