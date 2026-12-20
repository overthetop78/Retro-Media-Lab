using RetroMediaLab.Chips.Memory;
using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal sealed unsafe partial class PvrGraphicsModule : IHollyPvrDevice, IDisposable
{
    internal bool CustomTextureEnabled { get; set; }
    internal string[] TexturePaths { get; set; } = [];
    internal string TextureDumpPath { get; set; } = string.Empty;
    internal bool PreloadCustomTextures { get; set; }
    internal bool DumpTextures { get; set; }
    internal bool DumpUniqueTextures { get; set; }
    internal bool DumpReplacedTextures { get; set; }
    internal bool VSync { get; set; } = true;

    internal bool UseMipmaps { get; set; } = true;
    internal int TextureUpscale { get; set; } = 1;
    internal int MaxFilteredTextureSize { get; set; } = 256;
    internal bool LinearInterpolation { get; set; } = true;
    internal int AnisotropicFiltering { get; set; } = 1;
    internal int TextureFiltering { get; set; }

    internal bool Widescreen { get; set; }
    internal bool SuperWidescreen { get; set; }
    internal bool Rotate90 { get; set; }
    internal int RenderResolution { get; set; } = 480;
    internal bool IntegerScale { get; set; }

    internal bool PerStripSorting { get; set; }
    internal bool DelayFrameSwapping { get; set; } = !OperatingSystem.IsMacOS();
    internal uint[] CrosshairColor { get; } = new uint[4];
    internal int CrosshairSize { get; set; } = 40;
    internal bool DupeFrames { get; set; }
    internal bool FixUpscaleBleedingEdge { get; set; } = true;

    internal int MaxThreads { get; set; } = 3;
    internal long PixelBufferSize { get; set; } = 512L * 1024 * 1024;

    internal bool VideoRoutingScale { get; set; }
    internal int VideoRoutingVRes { get; set; } = 720;
    internal bool VideoRouting { get; set; }

    internal bool Fog { get; set; } = true;
    internal bool ModifierVolumes { get; set; } = true;

    internal bool EmulateFramebuffer { get; set; }
    internal bool RenderToTextureBuffer { get; set; }

    internal bool NativeDepthInterpolation { get; set; }
    internal int PerPixelLayers { get; set; } = 32;

    internal PvrRenderType RendererType { get; set; } = PvrRenderType.DirectX11;

    internal bool OpenGlChecks { get; set; }

    internal int ScreenStretching { get; set; } = 100;
    internal float ExtraDepthScale { get; set; } = 1f;
    internal bool TranslucentPolygonDepthMask { get; set; }

    internal bool ThreadedRendering { get; set; } = true;
    internal bool VblankPacing { get; set; }
    internal int SkipFrame { get; set; }
    internal int AutoSkipFrame { get; set; }

    internal HollyGraphicsHardware Hardware { get; set; }
    internal bool IsArcade => Hardware.Arcade;
    internal bool IsGeometryEnabled => Hardware.GeometryEnabled;
    internal PvrElan Geometry { get; }

    private HollyGraphicsHostInputs? _hostInputs;
    internal HollyGraphicsHostInputs HostInputs => _hostInputs
        ?? throw new InvalidOperationException(HollyGraphicsConstants.HostInputsMissing);
    internal void BindHostInputs(HollyGraphicsHostInputs inputs) => _hostInputs = inputs;
    internal void ClearHostInputs() => _hostInputs = null;
    internal PvrHostOverlay Overlay { get; } = new();
    internal PvrAssetStorage Assets { get; }

    private Func<int, bool> _isLightGun = static _ => false;
    private Func<int, (int X, int Y)> _pointingPosition = static _ => (-1, -1);
    private Func<bool> _lightGunGame = static () => false;
    private Func<bool> _fourPlayerGame = static () => false;

    internal void BindPointingInput(Func<int, bool> isLightGun,
        Func<int, (int X, int Y)> position, Func<bool> lightGunGame, Func<bool> fourPlayerGame)
    {
        _isLightGun = isLightGun;
        _pointingPosition = position;
        _lightGunGame = lightGunGame;
        _fourPlayerGame = fourPlayerGame;
    }

    internal bool IsLightGun(int port) => _isLightGun(port);
    internal (int X, int Y) ReadPointingPosition(int port) => _pointingPosition(port);
    internal bool IsLightGunGame => _lightGunGame();
    internal bool IsFourPlayerGame => _fourPlayerGame();

    internal void ClearPointingInput()
    {
        _isLightGun = static _ => false;
        _pointingPosition = static _ => (-1, -1);
        _lightGunGame = static () => false;
        _fourPlayerGame = static () => false;
    }

    private Action<PvrInterrupt, bool>? _interrupt;
    private Action? _inputLatch;
    private Action? _vblankOut;
    internal Func<bool>? IsFrameSyncActive { get; private set; }
    internal Action? NotifyFrameEnd { get; private set; }

    internal void BindFrameSynchronization(Func<bool>? isActive, Action? endFrame)
    {
        IsFrameSyncActive = isActive;
        NotifyFrameEnd = endFrame;
    }

    private Action _vblank = null!;
    private Action _stopCpu = null!;

    internal void BindExecutionHost(Action vblank, Action stopCpu)
    {
        _vblank = vblank;
        _stopCpu = stopCpu;
    }

    internal void ClearExecutionHost()
    {
        _vblank = null!;
        _stopCpu = null!;
        BindFrameSynchronization(null, null);
    }

    internal void NotifyVblank() => _vblank();
    internal void StopCpu() => _stopCpu();

    internal void BindSignals(Action<PvrInterrupt, bool>? interrupt, Action? inputLatch, Action? vblankOut)
    {
        _interrupt = interrupt;
        _inputLatch = inputLatch;
        _vblankOut = vblankOut;
    }

    internal void RaiseInterrupt(PvrInterrupt interrupt, bool secondary = false) => _interrupt?.Invoke(interrupt, secondary);
    internal void InputLatch() => _inputLatch?.Invoke();
    internal void VblankOut() => _vblankOut?.Invoke();

    private IHollyClock? _clock;
    private Func<ulong>? _readClockCycles;
    internal IHollyClock Clock => _clock ?? throw new InvalidOperationException(HollyGraphicsConstants.ClockMissing);
    internal ulong ReadClockCycles() => (_readClockCycles ?? throw new InvalidOperationException(HollyGraphicsConstants.ClockMissing))();
    internal PvrScanGenerator ScanGenerator { get; }

    internal void BindClock(IHollyClock clock, Func<ulong> readCycles)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(readCycles);
        _clock = clock;
        _readClockCycles = readCycles;
    }

    internal void ClearClock()
    {
        _clock = null;
        _readClockCycles = null;
    }

    internal byte[] TaTransitions { get; }
    internal PvrTaVertexParser Parser { get; }
    internal PvrTaContextStore Contexts { get; }
    internal PvrTaRenderQueue RenderQueue { get; }
    internal PvrRenderer Renderer { get; }
    internal PvrRegisterBank Registers { get; }
    internal PvrYuvDecoder Yuv { get; }
    internal PvrVramProtection VramProtection { get; }
    internal RamRegion VideoRam { get; } = new();
    internal uint VramSize => checked((uint)VideoRam.Size);
    internal uint VramMask => VramSize - 1;
    internal byte* VramPointer
    {
        get
        {
            fixed (byte* memory = &VideoRam[0])
                return memory;
        }
    }

    internal PvrGraphicsModule()
    {
        TaTransitions = PowerVr2Ta.GetTransitions(this);
        Geometry = new PvrElan(this);
        Parser = new PvrTaVertexParser(this);
        Assets = new PvrAssetStorage(this);
        CustomTextures = new PvrCustomTexture(this);
        Contexts = new PvrTaContextStore(this);
        RenderQueue = new PvrTaRenderQueue(this);
        Renderer = new PvrRenderer(this);
        Registers = new PvrRegisterBank(this);
        ScanGenerator = new PvrScanGenerator(this);
        VramProtection = new PvrVramProtection(this);
        Yuv = new PvrYuvDecoder(this);
    }
    internal PvrCustomTexture CustomTextures { get; }
    internal PvrEventManager Events { get; } = new();

    public void WriteTa(uint address, MemoryBurst32* data, uint count) => PvrMemory.TaWrite(Yuv, address, data, count);
    public void SubmitSort(MemoryBurst32* data, uint count) => PowerVr2Ta.VertexData(this, data, count);
    public void WriteTexture32(uint address, uint value) => PvrMemory.Write32(this, address, value, internalWrite: false);

    public void Dispose()
    {
        BindSignals(null, null, null);
        ClearExecutionHost();
        ClearPointingInput();
        try { ScanGenerator.Term(); }
        finally
        {
            try
            {
                try { RenderQueue.Dispose(); }
                finally
                {
                    try { Contexts.Dispose(); }
                    finally { CustomTextures.Dispose(); }
                }
            }
            finally
            {
                try { VramProtection.UnbindHostMemory(); }
                finally
                {
                    try { VideoRam.Free(); }
                    finally
                    {
                        ClearClock();
                        ClearHostInputs();
                        ClearDiagnostics();
                        Overlay.Clear();
                    }
                }
            }
        }
    }
}
