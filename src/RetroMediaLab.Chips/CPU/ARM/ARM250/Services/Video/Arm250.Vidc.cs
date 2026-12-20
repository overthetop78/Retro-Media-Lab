using RetroMediaLab.Chips.CPU.ARM.ARM250.Enums;
using Arm250VidcConstants = RetroMediaLab.Chips.CPU.ARM.ARM250.Constants.Arm250VidcConstants;

namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Services;

public sealed partial class Arm250
{

    /// <summary>VIDC1A : balayage programmable et FIFOs servis par le bus DMA de MEMC.</summary>
    private sealed partial class VideoController
        : RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Video
    {
        private readonly uint[] _registers = new uint[Arm250VidcConstants.RegisterCount];
        private readonly int[] _palette = new int[Arm250VidcConstants.PaletteAndCursorEntries];
        private readonly int[] _extendedPalette = new int[Arm250VidcConstants.ExtendedPaletteEntries];
        private readonly VideoFifo _videoFifo = new(Arm250VidcConstants.VideoFifoWords);
        private readonly VideoFifo _cursorFifo = new(Arm250VidcConstants.CursorFifoWords);
        private readonly VideoFifo _soundFifo = new(Arm250VidcConstants.SoundFifoWords);
        private int _pixelClockPhase;
        private bool _horizontalProgrammed;
        private bool _verticalProgrammed;

        public VideoController() => Reset();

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
            ? (FieldLength * PixelDivisor * (Interlaced ? Arm250VidcConstants.InterlaceFieldsPerFrame : 1)
                + Arm250VidcConstants.MasterHalfClocks - 1) / Arm250VidcConstants.MasterHalfClocks : null;
        public double? FramesPerSecond => FrameMasterClocks is { } clocks
            ? (double)Arm250VidcConstants.DefaultVideoClockHz / clocks : null;

        private uint Register(Arm250VidcRegister register) => _registers[(int)register >> Arm250VidcConstants.RegisterIndexShift];
        private int Timing(Arm250VidcRegister register) => (int)((Register(register) >> Arm250VidcConstants.TimingShift) & Arm250VidcConstants.TimingMask);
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
            Control = Register(Arm250VidcRegister.Control);
            Depth = (int)((Control >> Arm250VidcConstants.DepthShift) & Arm250VidcConstants.DepthMask);
            BitsPerPixel = 1 << Depth;
            PixelMask = (1u << BitsPerPixel) - 1;
            Interlaced = (Control & Arm250VidcConstants.InterlaceEnable) != 0;
            PixelDivisor = Arm250VidcConstants.PixelHalfClocks[(int)(Control & Arm250VidcConstants.PixelClockMask)];
            DmaTrigger = (int)((Control >> Arm250VidcConstants.DmaRequestShift) & Arm250VidcConstants.DmaRequestMask);
            HorizontalPeriod = (Timing(Arm250VidcRegister.HorizontalCycle) + 1) * Arm250VidcConstants.HorizontalUnits;
            VerticalPeriod = Timing(Arm250VidcRegister.VerticalCycle) + 1;
            HorizontalSyncEnd = (Timing(Arm250VidcRegister.HorizontalSync) + 1) * Arm250VidcConstants.HorizontalUnits;
            HorizontalDisplayStart = Timing(Arm250VidcRegister.HorizontalDisplayStart) * Arm250VidcConstants.HorizontalUnits + Arm250VidcConstants.DisplayOffsets[Depth];
            HorizontalDisplayEnd = Timing(Arm250VidcRegister.HorizontalDisplayEnd) * Arm250VidcConstants.HorizontalUnits + Arm250VidcConstants.DisplayOffsets[Depth];
            HorizontalBorderStart = Timing(Arm250VidcRegister.HorizontalBorderStart) * Arm250VidcConstants.HorizontalUnits + 1;
            HorizontalBorderEnd = Timing(Arm250VidcRegister.HorizontalBorderEnd) * Arm250VidcConstants.HorizontalUnits + 1;
            VerticalDisplayStart = Timing(Arm250VidcRegister.VerticalDisplayStart) + 1;
            VerticalDisplayEnd = Timing(Arm250VidcRegister.VerticalDisplayEnd) + 1;
            VerticalBorderStart = Timing(Arm250VidcRegister.VerticalBorderStart) + 1;
            VerticalBorderEnd = Timing(Arm250VidcRegister.VerticalBorderEnd) + 1;
            VerticalCursorStart = Timing(Arm250VidcRegister.VerticalCursorStart) + 1;
            VerticalCursorEnd = Timing(Arm250VidcRegister.VerticalCursorEnd) + 1;
            CursorStart = (int)((Register(Arm250VidcRegister.HorizontalCursor) >> Arm250VidcConstants.CursorShift) & Arm250VidcConstants.CursorMask) + Arm250VidcConstants.CursorOffset;
            FieldLength = HorizontalPeriod * VerticalPeriod;
            if (Interlaced) FieldLength += Timing(Arm250VidcRegister.HorizontalInterlace) * Arm250VidcConstants.HorizontalUnits;
            VideoWordsPerRaster = (Math.Max(0, HorizontalDisplayEnd - HorizontalDisplayStart) * BitsPerPixel + Arm250VidcConstants.WordBits - 1) / Arm250VidcConstants.WordBits;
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
            _drawingWidth = _completedWidth = Arm250VidcConstants.DefaultWidth;
            _drawingHeight = _completedHeight = Arm250VidcConstants.DefaultHeight;
            _drawing = new byte[_drawingWidth * _drawingHeight * Arm250VidcConstants.PixelBytes];
            _completed = new byte[_drawing.Length];
            RefreshTimings();
            ResetSound();
        }

        public void Write(uint value)
        {
            var register = (Arm250VidcRegister)((value >> Arm250VidcConstants.RegisterAddressShift) & Arm250VidcConstants.RegisterAddressMask);
            _registers[(int)register >> Arm250VidcConstants.RegisterIndexShift] = value;
            if (register <= Arm250VidcRegister.CursorLast)
            {
                var index = (int)register >> Arm250VidcConstants.RegisterIndexShift;
                _palette[index] = Rgb(value);
                if (index < Arm250VidcConstants.PaletteEntries) RefreshExtendedPalette(index);
            }
            else if (register is >= Arm250VidcRegister.StereoFirst and <= Arm250VidcRegister.StereoLast)
            {
                var channel = (((int)register >> Arm250VidcConstants.RegisterIndexShift) - 1) & Arm250VidcConstants.StereoPositionMask;
                _stereo[channel] = (byte)(value & Arm250VidcConstants.StereoPositionMask);
            }
            else if (register == Arm250VidcRegister.HorizontalCycle) _horizontalProgrammed = true;
            else if (register == Arm250VidcRegister.VerticalCycle) _verticalProgrammed = true;
            else if (register == Arm250VidcRegister.SoundFrequency) _soundRemaining = SoundPeriod;
            if (register is >= Arm250VidcRegister.HorizontalCycle and <= Arm250VidcRegister.VerticalCursorEnd or Arm250VidcRegister.Control)
                RefreshTimings();
        }

        private static int Rgb(uint value) =>
            ((int)(value & Arm250VidcConstants.PaletteComponentMask) * Arm250VidcConstants.PaletteScale << Arm250VidcConstants.BlueOutputShift) |
            ((int)((value >> Arm250VidcConstants.PaletteGreenShift) & Arm250VidcConstants.PaletteComponentMask) * Arm250VidcConstants.PaletteScale << Arm250VidcConstants.GreenOutputShift) |
            (int)((value >> Arm250VidcConstants.PaletteBlueShift) & Arm250VidcConstants.PaletteComponentMask) * Arm250VidcConstants.PaletteScale;

        private void RefreshExtendedPalette(int index)
        {
            var value = _registers[index];
            for (var pen = index; pen < Arm250VidcConstants.ExtendedPaletteEntries; pen += Arm250VidcConstants.PaletteEntries)
            {
                var red = (int)(value & Arm250VidcConstants.ExtendedRedMask) | ((pen >> Arm250VidcConstants.ExtendedRedSourceShift) & Arm250VidcConstants.ExtendedHighComponent);
                var green = (int)((value >> Arm250VidcConstants.PaletteGreenShift) & Arm250VidcConstants.ExtendedGreenMask) | ((pen >> Arm250VidcConstants.ExtendedGreenSourceShift) & Arm250VidcConstants.ExtendedGreenHighMask);
                var blue = (int)((value >> Arm250VidcConstants.PaletteBlueShift) & Arm250VidcConstants.ExtendedBlueMask) | ((pen >> Arm250VidcConstants.ExtendedBlueSourceShift) & Arm250VidcConstants.ExtendedHighComponent);
                _extendedPalette[pen] = (red * Arm250VidcConstants.PaletteScale << Arm250VidcConstants.BlueOutputShift) |
                    (green * Arm250VidcConstants.PaletteScale << Arm250VidcConstants.GreenOutputShift) | blue * Arm250VidcConstants.PaletteScale;
            }
        }

        public void SupplyVideoBurst(ReadOnlySpan<uint> words)
        {
            ValidateBurst(words);
            _videoFifo.Supply(words);
            _videoWordsFetched += Arm250VidcConstants.DmaWords;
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
            if (words.Length != Arm250VidcConstants.DmaWords) throw new ArgumentException(nameof(words));
        }

        public void AdvanceMasterClocks(int clocks)
        {
            if (clocks <= 0) return;
            AdvanceSound(clocks);
            if (!_horizontalProgrammed || !_verticalProgrammed) return;
            _pixelClockPhase += clocks * Arm250VidcConstants.MasterHalfClocks;
            var divisor = PixelDivisor;
            while (_pixelClockPhase >= divisor)
            {
                _pixelClockPhase -= divisor;
                PixelClock();
            }
        }
    }

}
