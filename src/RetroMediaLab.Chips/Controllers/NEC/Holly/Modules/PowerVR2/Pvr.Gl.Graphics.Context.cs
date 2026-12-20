namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal sealed unsafe class PvrGlGraphicsContext : PvrGraphicsContext
{
    private const uint MajorVersion = 0x821b;
    private const uint MinorVersion = 0x821c;
    private const uint InvalidEnum = 0x0500;

    private readonly Action _swap;
    private readonly Action<int> _setSwapInterval;
    private PvrOpenGlDriver? _imGuiDriver;
    private PvrGl? _binding;
    private int _major;
    private int _minor;
    private bool _isGles;
    private int _gameSwapInterval = 1;
    private bool _gameSwapIntervalChanged;
    private bool _disposed;

    internal PvrGlGraphicsContext(
        PvrGraphicsModule module,
        PvrDisplaySettings displaySettings,
        nint window,
        nint display,
        Func<string, nint> getProcAddress,
        Action swap,
        Action<int> setSwapInterval) : base(module, displaySettings, window, display)
    {
        ABuffer = new PvrGl4ABuffer(module);
        Matrices = new PvrTransformMatrix(module, displaySettings);
        OitUniforms = new PvrGl4ShaderUniforms(module);
        _swap = swap;
        _setSwapInterval = setSwapInterval;

        bool initialized = false;
        try
        {
            _binding = PvrGl.Bind(getProcAddress);
            FindGlVersion();
            if (_isGles && _major < 3)
            {
                string extensions = PvrGl.GetString(PvrGl.Extensions) ?? string.Empty;
                PackedDepthStencilSupported = extensions.Contains("GL_OES_packed_depth_stencil", StringComparison.Ordinal);
                Depth24Supported = extensions.Contains("GL_OES_depth24", StringComparison.Ordinal);
            }
            TextureCache = new PvrGlTextureCache(this);
            DriverName = PvrGl.GetString(PvrGl.Renderer) ?? "unknown";
            DriverVersion = PvrGl.GetString(PvrGl.Version) ?? "unknown";
            string vendor = PvrGl.GetString(PvrGl.Vendor) ?? string.Empty;
            IsMesaNouveau = string.Equals(vendor, "nouveau", StringComparison.OrdinalIgnoreCase)
                || (string.Equals(vendor, "Mesa", StringComparison.OrdinalIgnoreCase)
                    && DriverName.StartsWith("NV", StringComparison.Ordinal));
            IsAmd = vendor.StartsWith("ATI ", StringComparison.Ordinal)
                || DriverName.Contains(" ATI ", StringComparison.Ordinal)
                || DriverName.Contains(" AMD ", StringComparison.Ordinal);
            _imGuiDriver = new PvrOpenGlDriver(this, Module.Overlay.OpenGl);
            initialized = true;
        }
        finally
        {
            if (!initialized)
                Dispose();
        }
    }

    internal new PvrOpenGlDriver ImGuiDriver => _imGuiDriver ?? throw new ObjectDisposedException(nameof(PvrGlGraphicsContext));
    internal override string DriverName { get; } = "unknown";
    internal override string DriverVersion { get; } = "unknown";
    internal override bool IsAmd { get; }
    internal bool IsMesaNouveau { get; }
    internal bool PackedDepthStencilSupported { get; }
    internal bool Depth24Supported { get; }
    internal override bool HasPerPixel => _isGles
        ? _major > 3 || (_major == 3 && _minor >= 2)
        : _major > 4 || (_major == 4 && _minor >= 3);

    internal PvrGlTextureCache TextureCache { get; private set; } = null!;
    internal List<ushort> ShortIndices { get; } = [];
    internal uint FogTextureId;
    internal uint PaletteTextureId;
    internal uint LightgunTextureId;
    internal PvrGlContext.RenderToTexture RenderToTexture;
    internal PvrGlContext.OutputFramebuffer OutputFramebuffer;
    internal PvrGlContext.SecondOutputFramebuffer SecondOutputFramebuffer;
    internal PvrGlContext.DreamcastFramebuffer DreamcastFramebuffer;
    internal PvrGlContext.FramebufferScaling FramebufferScaling;
    internal PvrGlContext.VideoRouting VideoRouting;
    internal PvrGlQuadDrawer? QuadDrawer;
    internal readonly Dictionary<uint, PvrGlPipelineShader> GlesPrograms = [];
    internal readonly Dictionary<uint, PvrGl4PipelineShader> OitPrograms = [];
    internal PvrGlContext.ModifierVolumeShader GlesModifierShader;
    internal PvrGlContext.Naomi2ModifierVolumeShader GlesNaomiModifierShader;
    internal PvrGl4Context.ModifierVolumeShader OitModifierShader;
    internal PvrGl4Context.Naomi2ModifierVolumeShader OitNaomiModifierShader;
    internal PvrGlShaderUniforms GlesUniforms { get; } = new();
    internal PvrGl4ShaderUniforms OitUniforms { get; }
    internal PvrTransformMatrix Matrices { get; }
    internal PvrGlContext Capabilities { get; } = new();
    internal PvrGl4ABuffer ABuffer { get; }
    internal PvrGl4Context OitTargets { get; } = new();
    internal RenderContext? RenderContext;
    internal PvrGlContext.VertexBuffers GlesVertexBuffers { get; } = new();
    internal PvrGl4Context.VertexBuffers OitVertexBuffers { get; } = new();

    internal void ReleaseGeometryResources()
    {
        List<Exception>? errors = null;
        void Buffer(ref PvrGlBuffer? buffer)
        {
            try { ReleaseResource(ref buffer); }
            catch (Exception error) { (errors ??= []).Add(error); }
        }
        void VertexArray(PvrGlVertexArray array)
        {
            try { array.Term(); }
            catch (Exception error) { (errors ??= []).Add(error); }
        }

        try { ABuffer.TermABuffer(); }
        catch (Exception error) { (errors ??= []).Add(error); }
        try { ReleaseOitTargets(); }
        catch (Exception error) { (errors ??= []).Add(error); }
        VertexArray(GlesVertexBuffers.MainVao);
        VertexArray(GlesVertexBuffers.ModvolVao);
        Buffer(ref GlesVertexBuffers.Geometry);
        Buffer(ref GlesVertexBuffers.Modvols);
        Buffer(ref GlesVertexBuffers.Indices);
        for (int index = 0; index < OitVertexBuffers.Geometry.Length; index++)
        {
            Buffer(ref OitVertexBuffers.Geometry[index]);
            Buffer(ref OitVertexBuffers.Modvols[index]);
            Buffer(ref OitVertexBuffers.Indices[index]);
            Buffer(ref OitVertexBuffers.TrPolyParams[index]);
        }
        foreach (PvrGl4MainVertexArray array in OitVertexBuffers.MainVao)
            VertexArray(array);
        foreach (PvrGl4ModvolVertexArray array in OitVertexBuffers.ModvolVao)
            VertexArray(array);
        if (errors is not null)
            throw new AggregateException(errors);
    }


    internal void ReleaseOitTargets()
    {
        List<Exception>? errors = null;
        void Release(uint owned, int kind)
        {
            if (owned == 0)
                return;
            try
            {
                if (kind == 0)
                    PvrGl.CommandCache.DeleteTextures(1, &owned);
                else if (kind == 1)
                    PvrGl.DeleteFramebuffers(1, &owned);
                else
                    PvrGl.DeleteSamplers(1, &owned);
            }
            catch (Exception error) { (errors ??= []).Add(error); }
        }
        uint stencil = OitTargets.StencilTextureId;
        uint depth = OitTargets.DepthTextureId;
        OitTargets.StencilTextureId = OitTargets.DepthTextureId = 0;
        Release(stencil, 0);
        Release(depth, 0);
        for (int index = 0; index < OitTargets.OpaqueTextureId.Length; index++)
        {
            uint texture = OitTargets.OpaqueTextureId[index];
            uint framebuffer = OitTargets.GeometryFbo[index];
            uint sampler = OitTargets.TextureSamplers[index];
            OitTargets.OpaqueTextureId[index] = 0;
            OitTargets.GeometryFbo[index] = 0;
            OitTargets.TextureSamplers[index] = 0;
            Release(texture, 0);
            Release(framebuffer, 1);
            Release(sampler, 2);
        }
        OitTargets.MaxImageWidth = OitTargets.MaxImageHeight = 0;
        if (errors is not null)
            throw new AggregateException(errors);
    }

    internal void ReleaseShaderPrograms()
    {
        List<Exception>? errors = null;
        void Delete(ref uint program)
        {
            uint owned = program;
            program = 0;
            if (owned == 0)
                return;
            try
            {
                PvrGl.CommandCache.DeleteProgram(owned);
            }
            catch (Exception error)
            {
                (errors ??= []).Add(error);
            }
        }

        foreach (PvrGlPipelineShader shader in GlesPrograms.Values)
            Delete(ref shader.Program);
        GlesPrograms.Clear();
        foreach (PvrGl4PipelineShader shader in OitPrograms.Values)
            Delete(ref shader.Program);
        OitPrograms.Clear();
        Delete(ref GlesModifierShader.Program);
        Delete(ref GlesNaomiModifierShader.Program);
        Delete(ref OitModifierShader.Program);
        Delete(ref OitNaomiModifierShader.Program);
        if (errors is not null)
            throw new AggregateException(errors);
    }


    private static void ReleaseResource<T>(ref T? resource) where T : class, IDisposable
    {
        T? owned = resource;
        resource = null;
        owned?.Dispose();
    }

    internal void ReleaseOutputResources()
    {
        RenderContext = null;
        SecondOutputFramebuffer.Ready = false;


        try
        {
            ReleaseResource(ref QuadDrawer);
        }
        finally
        {
            try
            {
                ReleaseResource(ref RenderToTexture.Framebuffer);
            }
            finally
            {
                try
                {
                    ReleaseResource(ref OutputFramebuffer.Framebuffer);
                }
                finally
                {
                    try
                    {
                        ReleaseResource(ref SecondOutputFramebuffer.Framebuffer);
                    }
                    finally
                    {
                        try
                        {
                            ReleaseResource(ref FramebufferScaling.Framebuffer);
                        }
                        finally
                        {
                            try
                            {
                                ReleaseResource(ref VideoRouting.Framebuffer);
                            }
                            finally
                            {
                                uint texture = DreamcastFramebuffer.Texture;
                                DreamcastFramebuffer.Texture = 0;
                                if (texture != 0)
                                    PvrGl.CommandCache.DeleteTextures(1, &texture);
                            }
                        }
                    }
                }
            }
        }
    }

    internal void ReleaseLookupTextures()
    {
        uint fog = FogTextureId;
        uint palette = PaletteTextureId;
        uint lightgun = LightgunTextureId;
        FogTextureId = 0;
        PaletteTextureId = 0;
        LightgunTextureId = 0;
        try
        {
            if (fog != 0)
                PvrGl.CommandCache.DeleteTextures(1, &fog);
        }
        finally
        {
            try
            {
                if (palette != 0)
                    PvrGl.CommandCache.DeleteTextures(1, &palette);
            }
            finally
            {
                if (lightgun != 0)
                    PvrGl.CommandCache.DeleteTextures(1, &lightgun);
            }
        }
    }


    internal string ShaderTarget => _isGles
        ? (_major >= 3 ? "GLES3" : "GLES2")
        : (_major >= 3 ? "GL3" : "GL2");
    internal string ShaderVersionHeader => _isGles
        ? (_major >= 3 ? "#version 300 es" : string.Empty)
        : (_major >= 3 ? "#version 130" : "#version 120");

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

        _imGuiDriver = new PvrOpenGlDriver(this, Module.Overlay.OpenGl);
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
            try
            {
                try
                {
                    try
                    {
                        try
                        {
                            try
                            {
                                ReleaseGeometryResources();
                            }
                            finally
                            {
                                ReleaseShaderPrograms();
                            }
                        }
                        finally
                        {
                            ReleaseOutputResources();
                        }
                    }
                    finally
                    {
                        ReleaseLookupTextures();
                    }
                }
                finally
                {
                    try
                    {
                        TextureCache?.Clear();
                    }
                    finally
                    {
                        TextureCache?.Cleanup();
                    }
                }
            }
            finally
            {
                try
                {
                    PvrGl.Release(_binding);
                    _binding = null;
                }
                finally
                {
                    base.Dispose();
                }
            }
        }
    }
}
