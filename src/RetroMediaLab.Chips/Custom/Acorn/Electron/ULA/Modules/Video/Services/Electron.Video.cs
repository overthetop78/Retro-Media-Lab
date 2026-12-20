using ElectronVideoConstants = RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Constants.ElectronVideoConstants;
using ElectronVideoTimingConstants = RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Constants.ElectronVideoTimingConstants;
using RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Interfaces;

namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

/// <summary>Electron ULA pixel and memory counters, stepped at 16 MHz or in CPU periods.</summary>
internal sealed partial class ElectronVideo : IElectronVideo
{
    private readonly ElectronRamSequencer _ram;
    private readonly ElectronVideoTiming _timing = new();
    private readonly byte[] _registers = new byte[ElectronVideoConstants.PaletteRegisters];
    private readonly int[] _packedPalette = new int[ElectronVideoConstants.PaletteEntries];
    private byte[] _drawing = new byte[ElectronVideoConstants.FrameBytes];
    private byte[] _completed = new byte[ElectronVideoConstants.FrameBytes];
    private int _line;
    private int _raster;
    private int _start = ElectronVideoConstants.DefaultStart;
    private int _rowAddress = ElectronVideoConstants.DefaultStart;
    private int _byteAddress = ElectronVideoConstants.DefaultStart;
    private byte _data;
    private int _modeHeight = ElectronVideoConstants.Height;
    private int _modeRasters = ElectronVideoConstants.ActiveRasters;
    private int _bytePoints = ElectronVideoConstants.ByteBits;
    private int _pixelShift;
    private int _penMask = ElectronVideoConstants.TwoColorMask;

    public ElectronVideo(Func<int, byte> read) : this(new ElectronReadOnlyRamPins(read)) { }

    public ElectronVideo(IElectronRamPins ram) => _ram = new(ram);

    public int Mode { get; private set; }
    public int Line => _line;
    public int Dot => _timing.Dot;
    public int Clock => Dot / ElectronVideoConstants.PixelsPerCycle;
    public long Frame { get; private set; }
    public byte[] CompletedFrame => _completed;
    public bool LowBandwidth => _bytePoints == ElectronVideoConstants.LowBandwidthBytePoints;
    public bool HorizontalSyncActive => _timing.HorizontalSync;
    public bool CompositeSyncActive => _timing.CompositeSync;
    public bool ClockInterruptEdge { get; private set; }
    public bool DisplayEndInterruptEdge { get; private set; }
    public bool DisplayFetching => _line < _modeHeight && _raster < ElectronVideoConstants.ActiveRasters && Dot < ElectronVideoConstants.Width;
    public int VideoAddress { get; private set; } = ElectronVideoConstants.DefaultStart;
    public byte VideoData => _data;
    public Action<int>? LineStarted { get; set; }

    public void Reset()
    {
        _line = _raster = 0;
        _timing.Reset();
        _start = _rowAddress = _byteAddress = VideoAddress = ElectronVideoConstants.DefaultStart;
        SetMode(0);
        Frame = 0;
        _data = 0;
        ResetRam();
        _pixelColor = 0;
        ClockInterruptEdge = DisplayEndInterruptEdge = false;
        Array.Clear(_registers);
        Array.Clear(_packedPalette);
        Array.Clear(_drawing);
        Array.Clear(_completed);
    }

    public void SetMode(byte control)
    {
        Mode = (control >> ElectronVideoConstants.ModeShift) & ElectronVideoConstants.ModeMask;
        _modeHeight = ElectronVideoConstants.ModeHeight[Mode];
        _modeRasters = ElectronVideoConstants.ModeRasters[Mode];
        _bytePoints = (Mode & ElectronVideoConstants.LowBandwidthMask) != 0 ? ElectronVideoConstants.LowBandwidthBytePoints : ElectronVideoConstants.ByteBits;
        _pixelShift = ElectronVideoConstants.ModePixelShifts[Mode];
        var bits = ElectronVideoConstants.ModeBits[Mode];
        _penMask = bits == ElectronVideoConstants.OneBitPixel ? ElectronVideoConstants.TwoColorMask
            : bits == ElectronVideoConstants.TwoBitPixel ? ElectronVideoConstants.FourColorMask : ElectronVideoConstants.SixteenColorMask;
        if (_modeRasters == ElectronVideoConstants.ActiveRasters) _raster &= ElectronVideoConstants.RasterAddressMask;
    }

    public void WriteStart(bool high, byte value) => _start = high
        ? (_start & ElectronVideoConstants.StartRetainedLowMask) | ((value & ElectronVideoConstants.StartHighMask) << ElectronVideoConstants.StartHighShift)
        : (_start & ElectronVideoConstants.StartRetainedHighMask) | ((value & ElectronVideoConstants.StartLowMask) << ElectronVideoConstants.StartLowShift);

    public bool TickPixel()
    {
        var previousDot = Dot;
        TickRam(previousDot);
        RenderPoint(previousDot);
        _timing.Tick(_modeRasters == ElectronVideoConstants.SpacedRasters);
        return FinishClock(previousDot);
    }

    public bool Tick()
    {
        // Aligned CPU periods never cross a line or a data-byte boundary internally.
        // Render the eight actual points, but update the equivalent timing counters once.
        var previousDot = Dot;
        if ((previousDot & ElectronVideoConstants.CpuPointMask) == 0) return TickAlignedClock(previousDot);

        var field = false;
        var rtc = false;
        var display = false;
        for (var point = 0; point < ElectronVideoConstants.PixelsPerCycle; point++)
        {
            field |= TickPixel();
            rtc |= ClockInterruptEdge;
            display |= DisplayEndInterruptEdge;
        }
        ClockInterruptEdge = rtc;
        DisplayEndInterruptEdge = display;
        return field;
    }

    private bool FinishClock(int previousDot)
    {
        ClockInterruptEdge = _timing.RtcEdge;
        DisplayEndInterruptEdge = _timing.DisplayEndEdge;
        AdvanceMemory(previousDot, Dot == 0 ? ElectronVideoTimingConstants.ClocksPerLine : Dot);
        _line = _timing.Line;
        if (_timing.FieldEnded)
        {
            _raster = 0;
            _rowAddress = _byteAddress = FieldStart;
            Frame++;
            (_drawing, _completed) = (_completed, _drawing);
        }
        if (Dot == 0) LineStarted?.Invoke(_line);
        return _timing.FieldEnded;
    }
}
