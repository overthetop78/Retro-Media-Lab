using RetroMediaLab.Chips.Video.VLSI.VL86C310.Enums;
using RetroMediaLab.Chips.Video.VLSI.VL86C310.Interfaces;
using Vl86C310Constants = RetroMediaLab.Chips.Video.VLSI.VL86C310.Constants.Vl86C310Constants;

namespace RetroMediaLab.Chips.Video.VLSI.VL86C310.Services;

/// <summary>VIDC1A : balayage programmable et FIFOs servis par le bus DMA de MEMC.</summary>
public sealed partial class Vl86C310
{
    private readonly uint[] _registers = new uint[Vl86C310Constants.RegisterCount];
    private readonly int[] _palette = new int[Vl86C310Constants.PaletteAndCursorEntries];
    private readonly int[] _extendedPalette = new int[Vl86C310Constants.ExtendedPaletteEntries];
    private readonly Vl86C310Fifo _videoFifo = new(Vl86C310Constants.VideoFifoWords);
    private readonly Vl86C310Fifo _cursorFifo = new(Vl86C310Constants.CursorFifoWords);
    private readonly Vl86C310Fifo _soundFifo = new(Vl86C310Constants.SoundFifoWords);
    private int _pixelClockPhase;
    private bool _horizontalProgrammed;
    private bool _verticalProgrammed;

    public Vl86C310() => Reset();

    public uint Control { get; private set; }
    public int BitsPerPixel { get; private set; }
    private int Depth { get; set; }
    private bool Interlaced { get; set; }
    public bool VideoDmaRequest { get; private set; }
    public bool CursorDmaRequest { get; private set; }
    public bool SoundDmaRequest { get; private set; }
    public bool Flyback { get; private set; }
    public bool HighResolutionMonochrome { get; set; }
    public Action<bool>? FlybackChanged { get; set; }
    public Action? VideoFrameStarted { get; set; }
    public Action? CursorFrameStarted { get; set; }
    public long Frame { get; private set; }
    public int Raster => _line;
    public int HorizontalPixel => _x;
    public int? FrameMasterClocks => _horizontalProgrammed && _verticalProgrammed
        ? (FieldLength * PixelDivisor * (Interlaced ? Vl86C310Constants.InterlaceFieldsPerFrame : 1)
            + Vl86C310Constants.MasterHalfClocks - 1) / Vl86C310Constants.MasterHalfClocks : null;
    public double? FramesPerSecond => FrameMasterClocks is { } clocks
        ? (double)Vl86C310Constants.DefaultVideoClockHz / clocks : null;

    private uint Register(Vl86C310Register register) => _registers[(int)register >> Vl86C310Constants.RegisterIndexShift];
    private int Timing(Vl86C310Register register) => (int)((Register(register) >> Vl86C310Constants.TimingShift) & Vl86C310Constants.TimingMask);
    private int HorizontalPeriod { get; set; }
    private int VerticalPeriod { get; set; }
    private int HorizontalDisplayStart { get; set; }
    private int HorizontalDisplayEnd { get; set; }
    private int HorizontalBorderStart { get; set; }
    private int HorizontalBorderEnd { get; set; }
    private int VerticalDisplayStart { get; set; }
    private int VerticalDisplayEnd { get; set; }
    private int VerticalBorderStart { get; set; }
    private int VerticalBorderEnd { get; set; }
    private int VerticalCursorStart { get; set; }
    private int VerticalCursorEnd { get; set; }
    private int CursorStart { get; set; }
    private int HorizontalSyncEnd { get; set; }
    private int FieldLength { get; set; }
    private int VideoWordsPerRaster { get; set; }
    private int DmaTrigger { get; set; }
    private int PixelDivisor { get; set; }
    private uint PixelMask { get; set; }
    private bool DisplayRaster => _line >= VerticalDisplayStart && _line < VerticalDisplayEnd;
    private bool CursorRaster => _line >= VerticalCursorStart && _line < VerticalCursorEnd;

    // Register decoding is independent of the current beam position. Refresh on
    // each timing write so changes during an active raster take effect immediately.
    private void RefreshTimings()
    {
        Control = Register(Vl86C310Register.Control);
        Depth = (int)((Control >> Vl86C310Constants.DepthShift) & Vl86C310Constants.DepthMask);
        BitsPerPixel = 1 << Depth;
        PixelMask = (1u << BitsPerPixel) - 1;
        Interlaced = (Control & Vl86C310Constants.InterlaceEnable) != 0;
        PixelDivisor = Vl86C310Constants.PixelHalfClocks[(int)(Control & Vl86C310Constants.PixelClockMask)];
        DmaTrigger = (int)((Control >> Vl86C310Constants.DmaRequestShift) & Vl86C310Constants.DmaRequestMask);
        HorizontalPeriod = (Timing(Vl86C310Register.HorizontalCycle) + 1) * Vl86C310Constants.HorizontalUnits;
        VerticalPeriod = Timing(Vl86C310Register.VerticalCycle) + 1;
        HorizontalSyncEnd = (Timing(Vl86C310Register.HorizontalSync) + 1) * Vl86C310Constants.HorizontalUnits;
        HorizontalDisplayStart = Timing(Vl86C310Register.HorizontalDisplayStart) * Vl86C310Constants.HorizontalUnits + Vl86C310Constants.DisplayOffsets[Depth];
        HorizontalDisplayEnd = Timing(Vl86C310Register.HorizontalDisplayEnd) * Vl86C310Constants.HorizontalUnits + Vl86C310Constants.DisplayOffsets[Depth];
        HorizontalBorderStart = Timing(Vl86C310Register.HorizontalBorderStart) * Vl86C310Constants.HorizontalUnits + 1;
        HorizontalBorderEnd = Timing(Vl86C310Register.HorizontalBorderEnd) * Vl86C310Constants.HorizontalUnits + 1;
        VerticalDisplayStart = Timing(Vl86C310Register.VerticalDisplayStart) + 1;
        VerticalDisplayEnd = Timing(Vl86C310Register.VerticalDisplayEnd) + 1;
        VerticalBorderStart = Timing(Vl86C310Register.VerticalBorderStart) + 1;
        VerticalBorderEnd = Timing(Vl86C310Register.VerticalBorderEnd) + 1;
        VerticalCursorStart = Timing(Vl86C310Register.VerticalCursorStart) + 1;
        VerticalCursorEnd = Timing(Vl86C310Register.VerticalCursorEnd) + 1;
        CursorStart = (int)((Register(Vl86C310Register.HorizontalCursor) >> Vl86C310Constants.CursorShift) & Vl86C310Constants.CursorMask) + Vl86C310Constants.CursorOffset;
        FieldLength = HorizontalPeriod * VerticalPeriod;
        if (Interlaced) FieldLength += Timing(Vl86C310Register.HorizontalInterlace) * Vl86C310Constants.HorizontalUnits;
        VideoWordsPerRaster = (Math.Max(0, HorizontalDisplayEnd - HorizontalDisplayStart) * BitsPerPixel + Vl86C310Constants.WordBits - 1) / Vl86C310Constants.WordBits;
    }

    public void Reset()
    {
        Array.Clear(_registers);
        Array.Clear(_palette);
        Array.Clear(_extendedPalette);
        _videoFifo.Clear();
        _cursorFifo.Clear();
        _soundFifo.Clear();
        _horizontalProgrammed = _verticalProgrammed = false;
        _pixelClockPhase = 0;
        _x = _line = _fieldPixels = _fieldParity = 0;
        _videoBits = _cursorBits = _videoWordsFetched = _videoWordsTaken = 0;
        _videoWord = _cursorWord = 0;
        Frame = 0;
        Flyback = true;
        VideoDmaRequest = CursorDmaRequest = false;
        SoundDmaRequest = true;
        _drawingWidth = _completedWidth = Vl86C310Constants.DefaultWidth;
        _drawingHeight = _completedHeight = Vl86C310Constants.DefaultHeight;
        _drawing = new byte[_drawingWidth * _drawingHeight * Vl86C310Constants.PixelBytes];
        _completed = new byte[_drawing.Length];
        RefreshTimings();
        ResetSound();
    }

    public void Write(uint value)
    {
        var register = (Vl86C310Register)((value >> Vl86C310Constants.RegisterAddressShift) & Vl86C310Constants.RegisterAddressMask);
        _registers[(int)register >> Vl86C310Constants.RegisterIndexShift] = value;
        if (register <= Vl86C310Register.CursorLast)
        {
            var index = (int)register >> Vl86C310Constants.RegisterIndexShift;
            _palette[index] = Rgb(value);
            if (index < Vl86C310Constants.PaletteEntries) RefreshExtendedPalette(index);
        }
        else if (register is >= Vl86C310Register.StereoFirst and <= Vl86C310Register.StereoLast)
        {
            var channel = (((int)register >> Vl86C310Constants.RegisterIndexShift) - 1) & Vl86C310Constants.StereoPositionMask;
            _stereo[channel] = (byte)(value & Vl86C310Constants.StereoPositionMask);
        }
        else if (register == Vl86C310Register.HorizontalCycle) _horizontalProgrammed = true;
        else if (register == Vl86C310Register.VerticalCycle) _verticalProgrammed = true;
        else if (register == Vl86C310Register.SoundFrequency) _soundRemaining = SoundPeriod;
        if (register is >= Vl86C310Register.HorizontalCycle and <= Vl86C310Register.VerticalCursorEnd or Vl86C310Register.Control)
            RefreshTimings();
    }

    private static int Rgb(uint value) =>
        ((int)(value & Vl86C310Constants.PaletteComponentMask) * Vl86C310Constants.PaletteScale << Vl86C310Constants.BlueOutputShift) |
        ((int)((value >> Vl86C310Constants.PaletteGreenShift) & Vl86C310Constants.PaletteComponentMask) * Vl86C310Constants.PaletteScale << Vl86C310Constants.GreenOutputShift) |
        (int)((value >> Vl86C310Constants.PaletteBlueShift) & Vl86C310Constants.PaletteComponentMask) * Vl86C310Constants.PaletteScale;

    private void RefreshExtendedPalette(int index)
    {
        var value = _registers[index];
        for (var pen = index; pen < Vl86C310Constants.ExtendedPaletteEntries; pen += Vl86C310Constants.PaletteEntries)
        {
            var red = (int)(value & Vl86C310Constants.ExtendedRedMask) | ((pen >> Vl86C310Constants.ExtendedRedSourceShift) & Vl86C310Constants.ExtendedHighComponent);
            var green = (int)((value >> Vl86C310Constants.PaletteGreenShift) & Vl86C310Constants.ExtendedGreenMask) | ((pen >> Vl86C310Constants.ExtendedGreenSourceShift) & Vl86C310Constants.ExtendedGreenHighMask);
            var blue = (int)((value >> Vl86C310Constants.PaletteBlueShift) & Vl86C310Constants.ExtendedBlueMask) | ((pen >> Vl86C310Constants.ExtendedBlueSourceShift) & Vl86C310Constants.ExtendedHighComponent);
            _extendedPalette[pen] = (red * Vl86C310Constants.PaletteScale << Vl86C310Constants.BlueOutputShift) |
                (green * Vl86C310Constants.PaletteScale << Vl86C310Constants.GreenOutputShift) | blue * Vl86C310Constants.PaletteScale;
        }
    }

    public void SupplyVideoBurst(ReadOnlySpan<uint> words)
    {
        ValidateBurst(words);
        _videoFifo.Supply(words);
        _videoWordsFetched += Vl86C310Constants.DmaWords;
        VideoDmaRequest = false;
        RequestVideoData();
    }

    public void SupplyCursorBurst(ReadOnlySpan<uint> words)
    {
        ValidateBurst(words);
        _cursorFifo.Supply(words);
        CursorDmaRequest = false;
    }

    public void SupplySoundBurst(ReadOnlySpan<uint> words)
    {
        ValidateBurst(words);
        _soundFifo.Supply(words);
        SoundDmaRequest = false;
    }

    private static void ValidateBurst(ReadOnlySpan<uint> words)
    {
        if (words.Length != Vl86C310Constants.DmaWords) throw new ArgumentException(nameof(words));
    }

    public void AdvanceMasterClocks(int clocks)
    {
        if (clocks <= 0) return;
        AdvanceSound(clocks);
        if (!_horizontalProgrammed || !_verticalProgrammed) return;
        _pixelClockPhase += clocks * Vl86C310Constants.MasterHalfClocks;
        var divisor = PixelDivisor;
        while (_pixelClockPhase >= divisor)
        {
            _pixelClockPhase -= divisor;
            PixelClock();
        }
    }
}
