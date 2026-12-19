using RetroMediaLab.Chips.CPU.ARM.ARM250.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.ARM250.Constants.Arm250VidcConstants;

namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Services;

public sealed partial class Arm250
{

    /// <summary>VIDC1A : balayage programmable et FIFOs servis par le bus DMA de MEMC.</summary>
    private sealed partial class VideoController
        : RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Video
    {
        private readonly uint[] _registers = new uint[C.RegisterCount];
        private readonly int[] _palette = new int[C.PaletteAndCursorEntries];
        private readonly int[] _extendedPalette = new int[C.ExtendedPaletteEntries];
        private readonly VideoFifo _videoFifo = new(C.VideoFifoWords);
        private readonly VideoFifo _cursorFifo = new(C.CursorFifoWords);
        private readonly VideoFifo _soundFifo = new(C.SoundFifoWords);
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
            ? (FieldLength * PixelDivisor * (Interlaced ? C.InterlaceFieldsPerFrame : 1)
                + C.MasterHalfClocks - 1) / C.MasterHalfClocks : null;
        public double? FramesPerSecond => FrameMasterClocks is { } clocks
            ? (double)C.DefaultVideoClockHz / clocks : null;

        private uint Register(Arm250VidcRegister register) => _registers[(int)register >> C.RegisterIndexShift];
        private int Timing(Arm250VidcRegister register) => (int)((Register(register) >> C.TimingShift) & C.TimingMask);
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
            Depth = (int)((Control >> C.DepthShift) & C.DepthMask);
            BitsPerPixel = 1 << Depth;
            PixelMask = (1u << BitsPerPixel) - 1;
            Interlaced = (Control & C.InterlaceEnable) != 0;
            PixelDivisor = C.PixelHalfClocks[(int)(Control & C.PixelClockMask)];
            DmaTrigger = (int)((Control >> C.DmaRequestShift) & C.DmaRequestMask);
            HorizontalPeriod = (Timing(Arm250VidcRegister.HorizontalCycle) + 1) * C.HorizontalUnits;
            VerticalPeriod = Timing(Arm250VidcRegister.VerticalCycle) + 1;
            HorizontalSyncEnd = (Timing(Arm250VidcRegister.HorizontalSync) + 1) * C.HorizontalUnits;
            HorizontalDisplayStart = Timing(Arm250VidcRegister.HorizontalDisplayStart) * C.HorizontalUnits + C.DisplayOffsets[Depth];
            HorizontalDisplayEnd = Timing(Arm250VidcRegister.HorizontalDisplayEnd) * C.HorizontalUnits + C.DisplayOffsets[Depth];
            HorizontalBorderStart = Timing(Arm250VidcRegister.HorizontalBorderStart) * C.HorizontalUnits + 1;
            HorizontalBorderEnd = Timing(Arm250VidcRegister.HorizontalBorderEnd) * C.HorizontalUnits + 1;
            VerticalDisplayStart = Timing(Arm250VidcRegister.VerticalDisplayStart) + 1;
            VerticalDisplayEnd = Timing(Arm250VidcRegister.VerticalDisplayEnd) + 1;
            VerticalBorderStart = Timing(Arm250VidcRegister.VerticalBorderStart) + 1;
            VerticalBorderEnd = Timing(Arm250VidcRegister.VerticalBorderEnd) + 1;
            VerticalCursorStart = Timing(Arm250VidcRegister.VerticalCursorStart) + 1;
            VerticalCursorEnd = Timing(Arm250VidcRegister.VerticalCursorEnd) + 1;
            CursorStart = (int)((Register(Arm250VidcRegister.HorizontalCursor) >> C.CursorShift) & C.CursorMask) + C.CursorOffset;
            FieldLength = HorizontalPeriod * VerticalPeriod;
            if (Interlaced) FieldLength += Timing(Arm250VidcRegister.HorizontalInterlace) * C.HorizontalUnits;
            VideoWordsPerRaster = (Math.Max(0, HorizontalDisplayEnd - HorizontalDisplayStart) * BitsPerPixel + C.WordBits - 1) / C.WordBits;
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
            _drawingWidth = _completedWidth = C.DefaultWidth;
            _drawingHeight = _completedHeight = C.DefaultHeight;
            _drawing = new byte[_drawingWidth * _drawingHeight * C.PixelBytes];
            _completed = new byte[_drawing.Length];
            RefreshTimings();
            ResetSound();
        }

        public void Write(uint value)
        {
            var register = (Arm250VidcRegister)((value >> C.RegisterAddressShift) & C.RegisterAddressMask);
            _registers[(int)register >> C.RegisterIndexShift] = value;
            if (register <= Arm250VidcRegister.CursorLast)
            {
                var index = (int)register >> C.RegisterIndexShift;
                _palette[index] = Rgb(value);
                if (index < C.PaletteEntries) RefreshExtendedPalette(index);
            }
            else if (register is >= Arm250VidcRegister.StereoFirst and <= Arm250VidcRegister.StereoLast)
            {
                var channel = (((int)register >> C.RegisterIndexShift) - 1) & C.StereoPositionMask;
                _stereo[channel] = (byte)(value & C.StereoPositionMask);
            }
            else if (register == Arm250VidcRegister.HorizontalCycle) _horizontalProgrammed = true;
            else if (register == Arm250VidcRegister.VerticalCycle) _verticalProgrammed = true;
            else if (register == Arm250VidcRegister.SoundFrequency) _soundRemaining = SoundPeriod;
            if (register is >= Arm250VidcRegister.HorizontalCycle and <= Arm250VidcRegister.VerticalCursorEnd or Arm250VidcRegister.Control)
                RefreshTimings();
        }

        private static int Rgb(uint value) =>
            ((int)(value & C.PaletteComponentMask) * C.PaletteScale << C.BlueOutputShift) |
            ((int)((value >> C.PaletteGreenShift) & C.PaletteComponentMask) * C.PaletteScale << C.GreenOutputShift) |
            (int)((value >> C.PaletteBlueShift) & C.PaletteComponentMask) * C.PaletteScale;

        private void RefreshExtendedPalette(int index)
        {
            var value = _registers[index];
            for (var pen = index; pen < C.ExtendedPaletteEntries; pen += C.PaletteEntries)
            {
                var red = (int)(value & C.ExtendedRedMask) | ((pen >> C.ExtendedRedSourceShift) & C.ExtendedHighComponent);
                var green = (int)((value >> C.PaletteGreenShift) & C.ExtendedGreenMask) | ((pen >> C.ExtendedGreenSourceShift) & C.ExtendedGreenHighMask);
                var blue = (int)((value >> C.PaletteBlueShift) & C.ExtendedBlueMask) | ((pen >> C.ExtendedBlueSourceShift) & C.ExtendedHighComponent);
                _extendedPalette[pen] = (red * C.PaletteScale << C.BlueOutputShift) |
                    (green * C.PaletteScale << C.GreenOutputShift) | blue * C.PaletteScale;
            }
        }

        public void SupplyVideoBurst(ReadOnlySpan<uint> words)
        {
            ValidateBurst(words);
            _videoFifo.Supply(words);
            _videoWordsFetched += C.DmaWords;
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
            if (words.Length != C.DmaWords) throw new ArgumentException(nameof(words));
        }

        public void AdvanceMasterClocks(int clocks)
        {
            if (clocks <= 0) return;
            AdvanceSound(clocks);
            if (!_horizontalProgrammed || !_verticalProgrammed) return;
            _pixelClockPhase += clocks * C.MasterHalfClocks;
            var divisor = PixelDivisor;
            while (_pixelClockPhase >= divisor)
            {
                _pixelClockPhase -= divisor;
                PixelClock();
            }
        }
    }

}
