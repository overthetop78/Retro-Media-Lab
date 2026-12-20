using System.Diagnostics;
using System.IO;



namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

using static PvrRegisters;

internal sealed unsafe partial class PvrScanGenerator
{
    private readonly PvrGraphicsModule _module;

    internal PvrScanGenerator(PvrGraphicsModule module) => _module = module;

    private uint _elapsedScanlineCycles;
    private uint _scanlineCount = 512;
    private uint _currentScanline = uint.MaxValue;

#if DEBUG || DEBUGFAST
    private uint _vblankCount;
    private ulong _lastFps;
    private int _lastFrameCount;
#endif

    private const int PixelClock = 27 * 1000 * 1000;
    private uint _lineCycles;
    private uint _frameCycles;
    internal double VerticalRefreshRate => _frameCycles == 0
        ? 60
        : (double)Scheduler.Frequency / _frameCycles;
    internal int RenderEndScheduleId = -1;
    internal int VblankScheduleId = -1;

    private readonly double[] RealTimes = new double[4];
    private readonly ulong[] CpuCycles = new ulong[4];
    private uint _cpuTimeIndex;
    internal bool SH4FastEnough;
    internal uint FrameSkip;

    private uint _lightgunLine = 0xffff;
    private uint _lightgunHPosition;
    private bool _mapleInterruptPending;
    private uint _lightgunFlip;

    private IHollyClock Scheduler => _module.Clock;

    internal partial void CalculateSync()
    {
        uint pixelClock = (uint)(PixelClock / (_module.Registers.FB_R_CTRL.vclk_div != 0 ? 1 : 2));

        _scanlineCount = _module.Registers.SPG_LOAD.vcount + 1;

        _lineCycles = (uint)((ulong)Scheduler.Frequency * (_module.Registers.SPG_LOAD.hcount + 1) / pixelClock);
        if (_module.Registers.SPG_CONTROL.interlace != 0)
            _lineCycles /= 2;

        _frameCycles = _scanlineCount * _lineCycles;
        _currentScanline = 0;
        _elapsedScanlineCycles = 0;

        Scheduler.Request(VblankScheduleId, (int)_lineCycles);

#if LIBRETRO
        PvrPlatform.SetRetroFps(Scheduler.Frequency / ((double)_lineCycles * _scanlineCount));
#endif
    }

    private int GetNextSpgInterrupt()
    {
        if (_module.Registers.SPG_HBLANK_INT.hblank_int_mode == 2)
            return (int)_lineCycles;

        uint minimumScanline = _currentScanline + 1;
        uint minimumActive = _scanlineCount;

        if (minimumScanline <= _module.Registers.SPG_VBLANK_INT.vblank_in_interrupt_line_number)
            minimumActive = Math.Min(minimumActive, _module.Registers.SPG_VBLANK_INT.vblank_in_interrupt_line_number);

        if (minimumScanline <= _module.Registers.SPG_VBLANK_INT.vblank_out_interrupt_line_number)
            minimumActive = Math.Min(minimumActive, _module.Registers.SPG_VBLANK_INT.vblank_out_interrupt_line_number);

        if (minimumScanline <= _module.Registers.SPG_VBLANK.vstart)
            minimumActive = Math.Min(minimumActive, _module.Registers.SPG_VBLANK.vstart);

        if (minimumScanline <= _module.Registers.SPG_VBLANK.vbend)
            minimumActive = Math.Min(minimumActive, _module.Registers.SPG_VBLANK.vbend);

        if (_lightgunLine != 0xffff && minimumScanline <= _lightgunLine)
            minimumActive = Math.Min(minimumActive, _lightgunLine);

        if (_module.Registers.SPG_HBLANK_INT.hblank_int_mode == 0 && minimumScanline <= _module.Registers.SPG_HBLANK_INT.line_comp_val)
            minimumActive = Math.Min(minimumActive, _module.Registers.SPG_HBLANK_INT.line_comp_val);

        minimumActive = Math.Max(minimumActive, minimumScanline);

        return (int)((minimumActive - _currentScanline) * _lineCycles);
    }

    internal partial void Reschedule()
    {
        Scheduler.Request(VblankScheduleId, GetNextSpgInterrupt());
    }

    private int LineScheduleCallback( int tag, int cycles, int jitter, nint argument)
    {
        _elapsedScanlineCycles += unchecked((uint)(cycles + jitter));

        while (_elapsedScanlineCycles >= _lineCycles)
        {
            _currentScanline = (_currentScanline + 1) % _scanlineCount;
            _elapsedScanlineCycles -= _lineCycles;

            if (_module.Registers.SPG_VBLANK_INT.vblank_in_interrupt_line_number == _currentScanline)
            {
                if (_mapleInterruptPending)
                {
                    _mapleInterruptPending = false;
                    _module.InputLatch();
                }
                _module.RaiseInterrupt(PvrInterrupt.ScanInt1);
            }

            if (_module.Registers.SPG_VBLANK_INT.vblank_out_interrupt_line_number == _currentScanline)
            {
                _module.VblankOut();
                _module.RaiseInterrupt(PvrInterrupt.ScanInt2);
            }

            if (_module.Registers.SPG_VBLANK.vstart == _currentScanline)
                _module.Registers.SPG_STATUS.vsync = 1;

            if (_module.Registers.SPG_VBLANK.vbend == _currentScanline)
                _module.Registers.SPG_STATUS.vsync = 0;

            _module.Registers.SPG_STATUS.scanline = _currentScanline;

            switch (_module.Registers.SPG_HBLANK_INT.hblank_int_mode)
            {
                case 0:
                    if (_currentScanline == _module.Registers.SPG_HBLANK_INT.line_comp_val)
                        _module.RaiseInterrupt(PvrInterrupt.HBlank);
                    break;
                case 2:
                    _module.RaiseInterrupt(PvrInterrupt.HBlank);
                    break;
                case 1:
                    Trace.TraceWarning("Unimplemented HBLANK INT mode");
                    break;
                default:
                    Trace.TraceInformation("Invalid HBLANK INT mode");
                    break;
            }

            if (_currentScanline == 0)
            {
                if (_module.Registers.SPG_CONTROL.interlace != 0)
                    _module.Registers.SPG_STATUS.fieldnum = ~_module.Registers.SPG_STATUS.fieldnum;
                else
                    _module.Registers.SPG_STATUS.fieldnum = 0;

                _module.Renderer.Vblank();

                ulong now = PvrRuntime.GetTimeMs();
                _cpuTimeIndex = (_cpuTimeIndex + 1) % (uint)CpuCycles.Length;
                if (CpuCycles[_cpuTimeIndex] != 0)
                {
                    uint cycleSpan = (uint)(_module.ReadClockCycles() - CpuCycles[_cpuTimeIndex]);
                    ulong timeSpan = (ulong)(now - RealTimes[_cpuTimeIndex]);
                    float cpuSpeed = ((float)cycleSpan / timeSpan) / (Scheduler.Frequency / 100000);
                    SH4FastEnough = cpuSpeed >= 85f;
                }
                else
                {
                    SH4FastEnough = false;
                }
                CpuCycles[_cpuTimeIndex] = _module.ReadClockCycles();
                RealTimes[_cpuTimeIndex] = now;

#if TEST_AUTOMATION
                PvrInput.ReplayInput();
#endif

#if DEBUG || DEBUGFAST
                _vblankCount++;
                if (PvrRuntime.GetTimeMs() - _lastFps >= 2000)
                {
                    double seconds = ((double)PvrRuntime.GetTimeMs() - _lastFps) / 1000.0;
                    double framesPerSecond = unchecked((uint)_module.Renderer.FrameCount - (uint)_lastFrameCount) / seconds;
                    double vblanksPerSecond = _vblankCount / seconds;
                    double cpuSpeed = vblanksPerSecond * _frameCycles;
                    cpuSpeed /= 1000000.0;
                    double fullVblanks = (vblanksPerSecond / cpuSpeed) * 200.0;

                    _lastFrameCount = (int)_module.Renderer.FrameCount;
                    _vblankCount = 0;

                    string mode;
                    string resolution = _module.Registers.SPG_CONTROL.interlace != 0 ? "480i" : "240p";

                    if (_module.Registers.SPG_CONTROL.IsPAL())
                        mode = "PAL";
                    else if (_module.Registers.SPG_CONTROL.IsNTSC())
                        mode = "NTSC";
                    else
                    {
                        resolution = _module.Registers.SPG_CONTROL.interlace != 0 ? "480i" : "480p";
                        mode = "VGA";
                    }

                    double framesDone = cpuSpeed / 2;
                    double millisecondsPerDrawnFrame = 1 / framesDone * 1000;

                    double fullRenderRate = framesPerSecond + FrameSkip / seconds;

                    Trace.TraceInformation($"SPG - {millisecondsPerDrawnFrame:F2} - {cpuSpeed * 100 / 200:F2} - V: {vblanksPerSecond:F2} ({vblanksPerSecond / fullRenderRate:F2}, {mode}{resolution}{fullVblanks:F2}) R: {framesPerSecond:F2}+{FrameSkip / seconds:F2}");

                    FrameSkip = 0;
                    _lastFps = PvrRuntime.GetTimeMs();
                }
#endif
            }
            if (_lightgunLine != 0xffff && _lightgunLine == _currentScanline)
            {
                _mapleInterruptPending = false;
                _module.Registers.SPG_TRIGGER_POS = ((_lightgunLine & 0x3ff) << 16) | (_lightgunHPosition & 0x3ff);
                _module.InputLatch();
                _lightgunLine = 0xffff;
            }
        }

        return GetNextSpgInterrupt();
    }

    internal partial void ReadLightgunPosition(int x, int y)
    {
        _mapleInterruptPending = true;
        if (y < 0 || y >= 480 || x < 0 || x >= 640)
        {
            _lightgunLine = 0xffff;
        }
        else
        {
            _lightgunLine = (uint)(y / (_module.Registers.SPG_CONTROL.interlace != 0 ? 2 : 1)) + _module.Registers.SPG_VBLANK_INT.vblank_out_interrupt_line_number;
            _lightgunLine ^= (_lightgunFlip >> 1) & 1;
            _lightgunHPosition = (uint)(x + 286) ^ (_lightgunFlip & 1);
            _lightgunFlip++;
        }
    }

    internal partial bool Init()
    {
        bool initialized = false;
        try
        {
            RenderEndScheduleId = Scheduler.Register(0, _module.Renderer.EndRender);
            VblankScheduleId = Scheduler.Register(0, LineScheduleCallback);
            initialized = true;
            return true;
        }
        finally
        {
            if (!initialized)
                Term();
        }
    }

    internal partial void Term()
    {
        int renderEnd = RenderEndScheduleId;
        int vblank = VblankScheduleId;
        RenderEndScheduleId = VblankScheduleId = -1;
        try
        {
            if (renderEnd >= 0)
                Scheduler.Unregister(renderEnd);
        }
        finally
        {
            if (vblank >= 0)
                Scheduler.Unregister(vblank);
        }
    }

    internal partial void Reset(bool hard)
    {
        CalculateSync();

        SH4FastEnough = false;
        _cpuTimeIndex = 0;
        Array.Clear(CpuCycles);
        Array.Clear(RealTimes);
        _mapleInterruptPending = false;
        _lightgunLine = 0xffff;
        _lightgunHPosition = 0;
    }

    internal partial void ScheduleRenderDone(TaContext? context)
    {
        int cycles = 4096;
        if (context is not null)
        {
            if (_module.IsGeometryEnabled)
            {
                cycles = 1500000;
            }
            else
            {
                int size = 0;
                for (TaContext? current = context; current is not null; current = current.NextContext)
                    size += (int)(current.Tad.ThdData - current.Tad.ThdRoot);
                cycles = Math.Min(450000 + size * 100, 1500000);
            }
        }
        Scheduler.Request(RenderEndScheduleId, cycles);
    }

    private const int SaveVersion30 = 825;

    internal partial void Serialize(BinaryWriter writer)
    {
        writer.Write(_elapsedScanlineCycles);
        writer.Write(_mapleInterruptPending);
        writer.Write(_scanlineCount);
        writer.Write(_currentScanline);
        writer.Write(_lineCycles);
        writer.Write(_frameCycles);
        writer.Write(_lightgunLine);
        writer.Write(_lightgunHPosition);
    }

    internal partial void Deserialize(BinaryReader reader, int version)
    {
        if (version < SaveVersion30)
            reader.ReadUInt32();
        _elapsedScanlineCycles = reader.ReadUInt32();
        _mapleInterruptPending = reader.ReadBoolean();
        _scanlineCount = reader.ReadUInt32();
        _currentScanline = reader.ReadUInt32();
        _lineCycles = reader.ReadUInt32();
        _frameCycles = reader.ReadUInt32();
        _lightgunLine = reader.ReadUInt32();
        _lightgunHPosition = reader.ReadUInt32();
    }
}
