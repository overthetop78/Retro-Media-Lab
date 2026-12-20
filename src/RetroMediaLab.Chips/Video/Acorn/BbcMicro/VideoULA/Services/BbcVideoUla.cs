using RetroMediaLab.Chips.Video.Acorn.BbcMicro.VideoULA.Interfaces;
using BbcVideoUlaConstants = RetroMediaLab.Chips.Video.Acorn.BbcMicro.VideoULA.Constants.BbcVideoUlaConstants;

namespace RetroMediaLab.Chips.Video.Acorn.BbcMicro.VideoULA.Services;

/// <summary>VIDPROC BBC : horloges, sérialisation, palette et multiplexage RGB.</summary>
/// <remarks>Write représente une écriture de bus déjà sélectionnée par la carte. Reset est
/// l'initialisation déterministe de l'émulateur, pas une broche RESET inexistante de l'ULA.</remarks>
public sealed partial class BbcVideoUla : IBbcVideoUla
{
    public const int OutputColourBits = BbcVideoUlaConstants.ColourBits;
    public const int OutputColourMask = BbcVideoUlaConstants.ColourMask;

    private readonly byte[] _palette = new byte[BbcVideoUlaConstants.PaletteEntries];
    private readonly byte[] _colours = new byte[BbcVideoUlaConstants.PaletteEntries];
    private readonly ulong[] _packedColours = new ulong[BbcVideoUlaConstants.PackedPatternCount];
    private uint _paletteRevision = BbcVideoUlaConstants.InitialPaletteRevision;
    private int _pixelPeriod = BbcVideoUlaConstants.FastCharacterPeriod;
    private byte _control;
    private byte _data;
    private bool _cursor;
    private bool _teletextSelected;
    private bool _fastCrtc;
    private int _characterPeriodMask = BbcVideoUlaConstants.SlowCharacterPeriod - 1;
    private int _packedPatternBase;
    private int _packedShifts = BbcVideoUlaConstants.PackedMasterPeriods / BbcVideoUlaConstants.FastCharacterPeriod;
    private int _packedFill = BbcVideoUlaConstants.ShiftDataMask >> (BbcVideoUlaConstants.ShiftDataBits - BbcVideoUlaConstants.PackedMasterPeriods / BbcVideoUlaConstants.FastCharacterPeriod);
    private int _cursorPattern;
    public byte Control => _control;
    public byte Data { get => _data; set => _data = value; }
    public bool Cursor { get => _cursor; set => _cursor = value; }
    public bool TeletextSelected => _teletextSelected;
    public bool FastCrtc => _fastCrtc;

    public BbcVideoUla() => Reset();

    /// <summary>Équivalent aux trois setters successifs DATA, CURSOR, DE ; aucune horloge n'avance.</summary>
    public void SetCharacterInputs(byte data, bool cursor, bool displayEnabled)
    {
        _data = data;
        _cursor = cursor;
        if (_displayEnabled == displayEnabled) return;
        _displayEnabled = displayEnabled;
        UpdateOutput();
    }

    public void Write(ushort address, byte value)
    {
        if ((address & BbcVideoUlaConstants.RegisterSelectMask) == 0)
        {
            var changed = _control ^ value;
            _control = value;
            _teletextSelected = (value & BbcVideoUlaConstants.TeletextControlBit) != 0;
            _fastCrtc = (value & BbcVideoUlaConstants.FastCrtcBit) != 0;
            _pixelPeriod = BbcVideoUlaConstants.FastCharacterPeriod >> ((value >> BbcVideoUlaConstants.PixelRateShift) & BbcVideoUlaConstants.PixelRateMask);
            _characterPeriodMask = (_fastCrtc ? BbcVideoUlaConstants.FastCharacterPeriod : BbcVideoUlaConstants.SlowCharacterPeriod) - 1;
            _packedPatternBase = ((value >> BbcVideoUlaConstants.PixelRateShift) & BbcVideoUlaConstants.PixelRateMask) * (BbcVideoUlaConstants.ShiftDataMask + 1);
            _packedShifts = BbcVideoUlaConstants.PackedMasterPeriods / _pixelPeriod;
            _packedFill = BbcVideoUlaConstants.ShiftDataMask >> (BbcVideoUlaConstants.ShiftDataBits - _packedShifts);
            _cursorPattern = ((value & BbcVideoUlaConstants.FirstCursorBit) != 0 ? BbcVideoUlaConstants.FirstCursorSegment : 0)
                | ((value & BbcVideoUlaConstants.SecondCursorBit) != 0 ? BbcVideoUlaConstants.SecondCursorSegment : 0)
                | ((value & BbcVideoUlaConstants.LastCursorBit) != 0 ? BbcVideoUlaConstants.LastCursorSegments : 0);
            if ((changed & BbcVideoUlaConstants.FlashControlBit) != 0)
                for (var index = 0; index < BbcVideoUlaConstants.PaletteEntries; index++) UpdateColour(index);
        }
        else
        {
            var index = value >> BbcVideoUlaConstants.PaletteIndexShift;
            _palette[index] = (byte)(value & BbcVideoUlaConstants.PaletteValueMask);
            UpdateColour(index);
        }
        UpdateOutput();
    }

    private void UpdateColour(int index)
    {
        var raw = _palette[index];
        var complement = (raw & BbcVideoUlaConstants.FlashPaletteBit) == 0 || (_control & BbcVideoUlaConstants.FlashControlBit) == 0;
        var colour = (byte)((raw ^ (complement ? BbcVideoUlaConstants.ColourMask : 0)) & BbcVideoUlaConstants.ColourMask);
        if (_colours[index] == colour) return;
        _colours[index] = colour;
        if (unchecked(++_paletteRevision) == 0)
        {
            Array.Clear(_packedColours);
            _paletteRevision = BbcVideoUlaConstants.InitialPaletteRevision;
        }
    }

    public void Reset()
    {
        Array.Fill(_palette, (byte)BbcVideoUlaConstants.ColourMask);
        _control = _data = 0;
        _teletextSelected = _fastCrtc = _cursor = false;
        _pixelPeriod = BbcVideoUlaConstants.FastCharacterPeriod;
        _characterPeriodMask = BbcVideoUlaConstants.SlowCharacterPeriod - 1;
        _packedPatternBase = _cursorPattern = 0;
        _packedShifts = BbcVideoUlaConstants.PackedMasterPeriods / BbcVideoUlaConstants.FastCharacterPeriod;
        _packedFill = BbcVideoUlaConstants.ShiftDataMask >> (BbcVideoUlaConstants.ShiftDataBits - _packedShifts);
        _phase = 0;
        _masterClock = false;
        _shift = _logical = _cursorSegments = 0;
        _displayEnabled = _inverted = false;
        _teletextRgb = 0;
        for (var index = 0; index < BbcVideoUlaConstants.PaletteEntries; index++) UpdateColour(index);
        UpdateOutput();
    }
}
