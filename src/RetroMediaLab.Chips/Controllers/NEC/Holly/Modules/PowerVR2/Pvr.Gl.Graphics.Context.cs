namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal sealed unsafe class PvrGlGraphicsContext : PvrGraphicsContext
{
    private const uint MajorVersion = 0x821b;
    private const uint MinorVersion = 0x821c;
    private const uint InvalidEnum = 0x0500;

    private readonly Action _swap;
    private readonly Action<int> _setSwapInterval;
    private PvrOpenGlDriver? _imGuiDriver;
    private int _major;
    private int _minor;
    private bool _isGles;
    private int _gameSwapInterval = 1;
    private bool _gameSwapIntervalChanged;
    private bool _disposed;

    internal PvrGlGraphicsContext(
        nint window,
        nint display,
        Func<string, nint> getProcAddress,
        Action swap,
        Action<int> setSwapInterval) : base(window, display)
    {
        _swap = swap;
        _setSwapInterval = setSwapInterval;

        bool initialized = false;
        PvrGl.Bind(getProcAddress);
        try
        {
            FindGlVersion();
            DriverName = PvrGl.GetString(PvrGl.Renderer) ?? "unknown";
            DriverVersion = PvrGl.GetString(PvrGl.Version) ?? "unknown";
            string vendor = PvrGl.GetString(PvrGl.Vendor) ?? string.Empty;
            IsAmd = vendor.StartsWith("ATI ", StringComparison.Ordinal)
                || DriverName.Contains(" ATI ", StringComparison.Ordinal)
                || DriverName.Contains(" AMD ", StringComparison.Ordinal);
            _imGuiDriver = new PvrOpenGlDriver();
            initialized = true;
        }
        finally
        {
            if (!initialized)
                Dispose();
        }
    }

    internal new static PvrGlGraphicsContext Instance => (PvrGlGraphicsContext)PvrGraphicsContext.Instance!;
    internal new PvrOpenGlDriver ImGuiDriver => _imGuiDriver ?? throw new ObjectDisposedException(nameof(PvrGlGraphicsContext));
    internal override string DriverName { get; } = "unknown";
    internal override string DriverVersion { get; } = "unknown";
    internal override bool IsAmd { get; }
    internal override bool HasPerPixel => _isGles
        ? _major > 3 || (_major == 3 && _minor >= 2)
        : _major > 4 || (_major == 4 && _minor >= 3);

    internal int GetMajorVersion() => _major;
    internal int GetMinorVersion() => _minor;
    internal bool IsGles() => _isGles;

    private void FindGlVersion()
    {
        while (PvrGl.GetError() != PvrGl.NoError)
        {
        }

        int major = 0;
        int minor = 0;
        PvrGl.GetIntegerv(MajorVersion, &major);
        if (PvrGl.GetError() == InvalidEnum)
            major = 2;
        else
            PvrGl.GetIntegerv(MinorVersion, &minor);

        _major = major;
        _minor = minor;
        _isGles = PvrGl.GetString(PvrGl.Version)?.StartsWith("OpenGL ES", StringComparison.Ordinal) == true;
    }

    internal override void SetSwapInterval(int interval)
    {
        if (interval <= 0 || interval == _gameSwapInterval)
            return;

        _gameSwapInterval = interval;
        _gameSwapIntervalChanged = true;
    }

    internal void Swap()
    {
        if (_gameSwapIntervalChanged)
        {
            _setSwapInterval(_gameSwapInterval);
            _gameSwapIntervalChanged = false;
        }

        _swap();
    }

    internal void ResetUiDriver()
    {
        try
        {
            _imGuiDriver?.Dispose();
        }
        finally
        {
            _imGuiDriver = null;
        }

        _imGuiDriver = new PvrOpenGlDriver();
    }

    public override void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        try
        {
            _imGuiDriver?.Dispose();
        }
        finally
        {
            _imGuiDriver = null;
            PvrGl.Release();
            base.Dispose();
        }
    }
}
