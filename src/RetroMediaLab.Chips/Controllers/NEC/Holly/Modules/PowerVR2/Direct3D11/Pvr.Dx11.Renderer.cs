using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using RawRect = Vortice.RawRect;
using MapFlags = Vortice.Direct3D11.MapFlags;
using Vortice.DXGI;
using Vortice.Mathematics;
using static RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PowerVr2Ta;
using static RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PvrTaVertexParser;
using static RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PvrRegisters;
using static RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Direct3D11.PvrDx11DepthStencilStates.ModifierVolumeMode;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Direct3D11;

internal unsafe partial class PvrDx11Renderer
{
    private const int SharedMutexAbandoned = 0x80;
    private const int SharedMutexTimeout = 0x102;
    private const string SharedMutexAcquireFailure = "Unexpected shared DXGI mutex acquisition result.";
    private ID3D11Texture2D? _captureTexture;
    private ID3D11RenderTargetView? _captureTarget;
    private ID3D11Texture2D? _captureStagingTexture;
    private ID3D11Texture2D? _rttReadbackTexture;
    private ID3D11Texture2D? _framebufferReadbackTexture;
    private sealed class FrameReadbackSlot : IDisposable
    {
        internal ID3D11Texture2D? Texture;
        internal ID3D11Query? Completion;
        internal int Width, Height;
        internal long Sequence;
        internal TimeSpan Timestamp;

        public void Dispose()
        {
            try { Reset(ref Texture); }
            finally { Reset(ref Completion); }
        }
    }
    private readonly FrameReadbackSlot[] _frameReadbacks = [new(), new()];
    private int _frameReadbackHead, _frameReadbackCount;
    private sealed class SharedCaptureSlot : IDisposable
    {
        internal ID3D11Texture2D? Texture;
        internal ID3D11RenderTargetView? Target;
        internal IDXGIKeyedMutex? Mutex;
        internal nint Handle;
        internal long Generation;
        internal bool ConsumerAcquired;
        internal bool ReclaimPending;
        internal readonly Action Acquired;

        internal SharedCaptureSlot() => Acquired = () => Volatile.Write(ref ConsumerAcquired, true);

        public void Dispose()
        {
            Handle = 0;
            Generation = 0;
            ReclaimPending = false;
            try { Reset(ref Mutex); }
            finally
            {
                try { Reset(ref Target); }
                finally { Reset(ref Texture); }
            }
        }
    }
    private readonly SharedCaptureSlot[] _sharedCaptures = [new(), new()];
    private static long _sharedGeneration;
    private int _nextSharedCapture;
    private int _captureWidth;
    private int _captureHeight;

    private static readonly InputElementDescription[] MainLayout =
    [
        new("POSITION", 0, Format.R32G32B32_Float, (uint)Marshal.OffsetOf<TaVertex>(nameof(TaVertex.X)), 0, InputClassification.PerVertexData, 0),
        new("COLOR", 0, Format.B8G8R8A8_UNorm, (uint)Marshal.OffsetOf<TaVertex>(nameof(TaVertex.Col)), 0, InputClassification.PerVertexData, 0),
        new("COLOR", 1, Format.B8G8R8A8_UNorm, (uint)Marshal.OffsetOf<TaVertex>(nameof(TaVertex.Spc)), 0, InputClassification.PerVertexData, 0),
        new("TEXCOORD", 0, Format.R32G32_Float, (uint)Marshal.OffsetOf<TaVertex>(nameof(TaVertex.U)), 0, InputClassification.PerVertexData, 0),
        new("NORMAL", 0, Format.R32G32B32_Float, (uint)Marshal.OffsetOf<TaVertex>(nameof(TaVertex.Nx)), 0, InputClassification.PerVertexData, 0)
    ];

    private static readonly InputElementDescription[] ModVolLayout =
    [
        new("POSITION", 0, Format.R32G32B32_Float, (uint)Marshal.OffsetOf<ModTriangle>(nameof(ModTriangle.X0)), 0, InputClassification.PerVertexData, 0)
    ];

    internal override bool Init()
    {
        PvrRuntime.Log.Notice("DX11 renderer initializing");
        Device = HostContext.Device;
        DeviceContext = HostContext.DeviceContext;
        if (Device == null || DeviceContext == null)
        {
            PvrRuntime.Log.Warn("Null device or device context. Aborting");
            return false;
        }

        _shaders = HostContext.Shaders;
        Samplers = HostContext.Samplers;
        bool success = _shaders.GetVertexShader(true, true) != null;
        using (Blob? blob = _shaders.GetVertexShaderBlob())
            success = success && Device.CreateInputLayout(MainLayout, blob!, out MainInputLayout).Success;
        using (Blob? blob = _shaders.GetMVVertexShaderBlob())
            success = success && Device.CreateInputLayout(ModVolLayout, blob!, out ModVolInputLayout).Success;

        {
            BufferDescription desc = default;
            desc.ByteWidth = (uint)((((sizeof(VertexConstants) - 1) >> 4) + 1) << 4);
            desc.Usage = ResourceUsage.Dynamic;
            desc.BindFlags = BindFlags.ConstantBuffer;
            desc.CPUAccessFlags = CpuAccessFlags.Write;
            success = success && Device.CreateBuffer(desc, null, out _vtxConstants).Success;

            desc.ByteWidth = (uint)((((sizeof(PixelConstants) - 1) >> 4) + 1) << 4);
            success = success && Device.CreateBuffer(desc, null, out _pxlConstants).Success;

            desc.ByteWidth = (uint)((((sizeof(PixelPolyConstants) - 1) >> 4) + 1) << 4);
            success = success && Device.CreateBuffer(desc, null, out PxlPolyConstants).Success;
        }

        {
            RasterizerDescription desc = default;
            desc.FillMode = FillMode.Solid;
            desc.CullMode = CullMode.None;
            desc.FrontCounterClockwise = true;
            desc.ScissorEnable = true;
            desc.DepthClipEnable = false;
            Device.CreateRasterizerState(desc, out _rasterCullNone);
            desc.CullMode = CullMode.Front;
            Device.CreateRasterizerState(desc, out _rasterCullFront);
            desc.CullMode = CullMode.Back;
            Device.CreateRasterizerState(desc, out _rasterCullBack);
        }

        {
            Texture2DDescription desc = default;
            desc.Width = 32;
            desc.Height = 32;
            desc.ArraySize = 1;
            desc.SampleDescription.Count = 1;
            desc.Usage = ResourceUsage.Default;
            desc.BindFlags = BindFlags.ShaderResource;
            desc.Format = Format.B8G8R8A8_UNorm;
            desc.MipLevels = 1;
            Device.CreateTexture2D(desc, out _paletteTexture);

            ShaderResourceViewDescription viewDesc = default;
            viewDesc.Format = desc.Format;
            viewDesc.ViewDimension = ShaderResourceViewDimension.Texture2D;
            viewDesc.Texture2D.MipLevels = 1;
            Device.CreateShaderResourceView(_paletteTexture, viewDesc, out _paletteTextureView);
        }

        {
            Texture2DDescription desc = default;
            desc.Width = 128;
            desc.Height = 2;
            desc.ArraySize = 1;
            desc.SampleDescription.Count = 1;
            desc.Usage = ResourceUsage.Default;
            desc.BindFlags = BindFlags.ShaderResource;
            desc.Format = Format.A8_UNorm;
            desc.MipLevels = 1;
            Device.CreateTexture2D(desc, out _fogTexture);

            ShaderResourceViewDescription viewDesc = default;
            viewDesc.Format = desc.Format;
            viewDesc.ViewDimension = ShaderResourceViewDimension.Texture2D;
            viewDesc.Texture2D.MipLevels = 1;
            Device.CreateShaderResourceView(_fogTexture, viewDesc, out _fogTextureView);
        }

        {
            Texture2DDescription desc = default;
            desc.Width = 8;
            desc.Height = 8;
            desc.ArraySize = 1;
            desc.SampleDescription.Count = 1;
            desc.Usage = ResourceUsage.Default;
            desc.BindFlags = BindFlags.ShaderResource;
            desc.Format = Format.B8G8R8A8_UNorm;
            desc.MipLevels = 1;
            Device.CreateTexture2D(desc, out _whiteTexture);

            ShaderResourceViewDescription viewDesc = default;
            viewDesc.Format = desc.Format;
            viewDesc.ViewDimension = ShaderResourceViewDimension.Texture2D;
            viewDesc.Texture2D.MipLevels = 1;
            Device.CreateShaderResourceView(_whiteTexture, viewDesc, out _whiteTextureView);

            uint* texData = stackalloc uint[8 * 8];
            new Span<uint>(texData, 8 * 8).Fill(uint.MaxValue);
            DeviceContext.UpdateSubresource(_whiteTexture, 0, null, (nint)texData, 8 * sizeof(uint), 8 * sizeof(uint) * 8);
        }

        _quad = new PvrDx11Quad();
        _quad.Init(Device, DeviceContext, _shaders);
        N2Helper.Init(Device, DeviceContext);

        UpdateFogTable = true;

        if (!success)
        {
            PvrRuntime.Log.Warn("DirectX 11 renderer initialization failed");
            Term();
        }
        FrameRendered = false;

        return success;
    }

    internal override void Term()
    {
        try
        {
            PvrRuntime.Log.Notice("DX11 renderer terminating");
#if VIDEO_ROUTING
            PvrVideoRouting.TerminateDirectX();
#endif
            N2Helper.Term();
        }
        finally
        {
            try
            {
                ReleaseSharedCapture();
                ReleaseCaptureTextures();
            }
            finally
            {
                try { InvalidateFrameReadbacks(); }
                finally
                {
                    try { Reset(ref _rttReadbackTexture); }
                    finally { Reset(ref _framebufferReadbackTexture); }
                }
            }
            Reset(ref _vtxConstants);
            Reset(ref _pxlConstants);
            Reset(ref FbTex);
            Reset(ref FbTextureView);
            Reset(ref FbRenderTarget);
            Reset(ref _fbScaledRenderTarget);
            Reset(ref _fbScaledTextureView);
            Reset(ref _fbScaledTexture);
            Reset(ref _quad);
            DeviceContext = null!;
            Device = null!;
            Reset(ref _vrStagingTexture);
            Reset(ref _vrStagingTextureSRV);
            Reset(ref _vrScaledTexture);
            Reset(ref _vrScaledRenderTarget);
            Reset(ref DepthTex);
            Reset(ref DepthTexView);
            Reset(ref MainInputLayout);
            Reset(ref ModVolInputLayout);
            Reset(ref PxlPolyConstants);
            Reset(ref VertexBuffer);
            Reset(ref IndexBuffer);
            Reset(ref ModvolBuffer);
            Reset(ref RttRenderTarget);
            Reset(ref _dcfbTexture);
            Reset(ref _dcfbTextureView);
            Reset(ref _paletteTexture);
            Reset(ref _paletteTextureView);
            Reset(ref _fogTexture);
            Reset(ref _fogTextureView);
            Reset(ref _rttTexture);
            Reset(ref _rttDepthTex);
            Reset(ref _rttDepthTexView);
            Reset(ref _whiteTexture);
            Reset(ref _whiteTextureView);
            Reset(ref _rasterCullNone);
            Reset(ref _rasterCullFront);
            Reset(ref _rasterCullBack);
            BlendStates.Term();
            DepthStencilStates.Term();
            _texCache.Dispose();
        }
    }

    protected void CreateDepthTexAndView(ref ID3D11Texture2D? texture, ref ID3D11DepthStencilView? view,
        int width, int height, Format format = Format.D24_UNorm_S8_UInt, BindFlags bindFlags = 0)
    {
        Reset(ref view);
        Reset(ref texture);
        Texture2DDescription desc = default;
        desc.Width = (uint)width;
        desc.Height = (uint)height;
        desc.MipLevels = 1;
        desc.ArraySize = 1;
        desc.Format = format;
        desc.SampleDescription.Count = 1;
        desc.Usage = ResourceUsage.Default;
        desc.BindFlags = BindFlags.DepthStencil | bindFlags;
        var result = Device.CreateTexture2D(desc, out texture);
        if (result.Failure)
            PvrRuntime.Log.Warn("Depth/stencil creation failed");

        DepthStencilViewDescription viewDesc = default;
        viewDesc.Format = format == Format.R32G8X24_Typeless ? Format.D32_Float_S8X24_UInt : Format.D24_UNorm_S8_UInt;
        viewDesc.ViewDimension = DepthStencilViewDimension.Texture2D;
        result = Device.CreateDepthStencilView(texture, viewDesc, out view);
        if (result.Failure)
            PvrRuntime.Log.Warn("Depth/stencil view creation failed");
    }

    protected void CreateTexAndRenderTarget(ref ID3D11Texture2D? texture,
        ref ID3D11RenderTargetView? renderTarget, int width, int height, ResourceOptionFlags options = ResourceOptionFlags.None)
    {
        Reset(ref texture);
        Reset(ref renderTarget);
        Texture2DDescription desc = default;
        desc.Width = (uint)width;
        desc.Height = (uint)height;
        desc.ArraySize = 1;
        desc.SampleDescription.Count = 1;
        desc.Usage = ResourceUsage.Default;
        desc.BindFlags = BindFlags.ShaderResource | BindFlags.RenderTarget;
        desc.Format = Format.B8G8R8A8_UNorm;
        desc.MiscFlags = options;
        desc.MipLevels = 1;

        var result = Device.CreateTexture2D(desc, out texture);
        if (result.Failure)
        {
            PvrRuntime.Log.Warn("Framebuffer texture creation failed");
            return;
        }

        result = Device.CreateRenderTargetView(texture, null, out renderTarget);
        if (result.Failure)
        {
            PvrRuntime.Log.Warn("Framebuffer render target creation failed");
            return;
        }
        if (options == ResourceOptionFlags.None)
            DeviceContext.ClearRenderTargetView(renderTarget, new Color4(0f, 0f, 0f, 0f));
    }

    protected virtual void Resize(int w, int h)
    {
        if (Width == (uint)w && Height == (uint)h)
            return;
        Width = (uint)w;
        Height = (uint)h;

        {
            Reset(ref FbTextureView);
            CreateTexAndRenderTarget(ref FbTex, ref FbRenderTarget, (int)Width, (int)Height);

            ShaderResourceViewDescription viewDesc = default;
            viewDesc.Format = Format.B8G8R8A8_UNorm;
            viewDesc.ViewDimension = ShaderResourceViewDimension.Texture2D;
            viewDesc.Texture2D.MipLevels = 1;
            Device.CreateShaderResourceView(FbTex, viewDesc, out FbTextureView);
        }

        CreateDepthTexAndView(ref DepthTex, ref DepthTexView, (int)Width, (int)Height);

        FrameRendered = false;
        FrameRenderedOnce = false;
    }

    protected bool EnsureBufferSize(ref ID3D11Buffer? buffer, BindFlags bind, ref uint currentSize, uint minSize)
    {
        if (minSize <= currentSize && buffer != null)
            return true;
        if (currentSize == 0)
            currentSize = minSize;
        else
            while (currentSize < minSize)
                currentSize *= 2;
        Reset(ref buffer);
        BufferDescription desc = default;
        desc.ByteWidth = currentSize;
        desc.Usage = ResourceUsage.Dynamic;
        desc.BindFlags = bind;
        desc.CPUAccessFlags = CpuAccessFlags.Write;
        return Device.CreateBuffer(desc, null, out buffer).Success;
    }

    internal override PvrBaseTextureCacheData? GetTexture(TSP tsp, TCW tcw, int area = 0)
    {
        PvrDx11Texture? texture = _texCache.GetTextureCacheData(tsp, tcw, area);
        if (texture.NeedsUpdate())
        {
            if (!texture.Update())
                texture = null;
        }
        else if (texture.IsCustomTextureAvailable())
        {
            if (texture.Texture is { } previousTexture)
                _texCache.DeleteLater(previousTexture);
            Reset(ref texture.Texture);
            texture.LoadCustomTexture();
        }
        return texture;
    }

    internal override void Process(TaContext context)
    {
        RendContext = context.Rend;
        if (ResetTextureCache)
        {
            _texCache.Clear();
            ResetTextureCache = false;
        }
        _texCache.Cleanup();
        if (!context.Rend.IsRtt && context.Rend.SwapInterval > 0)
            HostContext.SetSwapInterval(context.Rend.SwapInterval);
        HostContext.Module.Parser.Parse(HostContext.Module, context, true);
    }

    protected void ResetContextState()
    {
        PvrDx11Bindings.SetTargetsAndAccessViews(DeviceContext, 0, null, 0, 0, 0, null, null);
        DeviceContext.PSSetShader(null);
        DeviceContext.GSSetShader(null);
        DeviceContext.HSSetShader(null);
        DeviceContext.DSSetShader(null);
        DeviceContext.CSSetShader(null);
        DeviceContext.VSSetShader(null);
        nint* nullView = stackalloc nint[128];
        new Span<nint>(nullView, 128).Clear();
        PvrDx11Bindings.SetComputeResources(DeviceContext, 0, 128, nullView);
        PvrDx11Bindings.SetDomainResources(DeviceContext, 0, 128, nullView);
        PvrDx11Bindings.SetGeometryResources(DeviceContext, 0, 128, nullView);
        PvrDx11Bindings.SetHullResources(DeviceContext, 0, 128, nullView);
        PvrDx11Bindings.SetPixelResources(DeviceContext, 0, 128, nullView);
        PvrDx11Bindings.SetVertexResources(DeviceContext, 0, 128, nullView);
        DeviceContext.SetPredication(null, false);
        DeviceContext.SOSetTargets(0, [], []);
    }

    protected void ConfigVertexShader()
    {
        Matrices.CalcMatrices(RendContext, (int)RendContext.FramebufferWidth, (int)RendContext.FramebufferHeight);
        SetBaseScissor();

        if (RendContext.IsRtt)
            PrepareRttRenderTarget(RendContext.FbWSof1 & HostContext.Module.VramMask);
        else
            DeviceContext.RSSetViewport(new Viewport(0, 0, RendContext.FramebufferWidth, RendContext.FramebufferHeight, 0f, 1f));

        VertexConstants constants = default;
        Matrix4x4 matrix = Matrices.GetNormalMatrix();
        Buffer.MemoryCopy(&matrix, constants.TransMatrix, 16 * sizeof(float), 16 * sizeof(float));
        constants.LeftPlane[0] = 1;
        constants.LeftPlane[3] = 1;
        constants.RightPlane[0] = -1;
        constants.RightPlane[3] = 1;
        constants.TopPlane[1] = 1;
        constants.TopPlane[3] = 1;
        constants.BottomPlane[1] = -1;
        constants.BottomPlane[3] = 1;
        UploadMapped(_vtxConstants!, &constants, sizeof(VertexConstants));
        DeviceContext.VSSetConstantBuffer(0, _vtxConstants);
    }

    protected void UploadGeometryBuffers()
    {
        PvrSorter.SetFirstProvokingVertex(RendContext);
        uint size = (uint)(RendContext.Verts.Count * sizeof(TaVertex));
        bool result = EnsureBufferSize(ref VertexBuffer, BindFlags.VertexBuffer, ref _vertexBufferSize, size);
        HostContext.Module.Verify(result);
        fixed (TaVertex* vertices = CollectionsMarshal.AsSpan(RendContext.Verts))
            UploadMapped(VertexBuffer!, vertices, size);

        size = (uint)(RendContext.Idx.Count * sizeof(uint));
        result = EnsureBufferSize(ref IndexBuffer, BindFlags.IndexBuffer, ref _indexBufferSize, size);
        HostContext.Module.Verify(result);
        fixed (uint* indices = CollectionsMarshal.AsSpan(RendContext.Idx))
            UploadMapped(IndexBuffer!, indices, size);

        if (HostContext.Module.ModifierVolumes && RendContext.ModTrig.Count != 0)
        {
            size = (uint)(RendContext.ModTrig.Count * sizeof(ModTriangle));
            result = EnsureBufferSize(ref ModvolBuffer, BindFlags.VertexBuffer, ref _modvolBufferSize, size);
            HostContext.Module.Verify(result);
            fixed (ModTriangle* modifiers = CollectionsMarshal.AsSpan(RendContext.ModTrig))
                UploadMapped(ModvolBuffer!, modifiers, size);
        }
        DeviceContext.BindVertexBuffer(0, VertexBuffer, (uint)sizeof(TaVertex), 0);
        DeviceContext.IASetIndexBuffer(IndexBuffer, Format.R32_UInt, 0);
    }

    protected void SetupPixelShaderConstants()
    {
        Unsafe.SkipInit(out PixelConstants pixelConstants);
        HostContext.Module.Registers.FOG_COL_VERT.GetRGBColor(new Span<float>(pixelConstants.FogColVert, 4));
        HostContext.Module.Registers.FOG_COL_RAM.GetRGBColor(new Span<float>(pixelConstants.FogColRam, 4));
        pixelConstants.FogDensity = HostContext.Module.Registers.FOG_DENSITY.Get() * HostContext.Module.ExtraDepthScale;
        pixelConstants.ShadowScale = HostContext.Module.Registers.FPU_SHAD_SCALE.scale_factor / 256f;
        RendContext.FogClampMin.GetRGBAColor(new Span<float>(pixelConstants.ColorClampMin, 4));
        RendContext.FogClampMax.GetRGBAColor(new Span<float>(pixelConstants.ColorClampMax, 4));
        pixelConstants.AlphaTestValue = (HostContext.Module.Registers.PT_ALPHA_REF & 0xff) / 255f;
        Dithering = HostContext.Module.EmulateFramebuffer && RendContext.FbWCtrl.fb_dither != 0
            && RendContext.FbWCtrl.fb_packmode <= 3;
        if (Dithering)
        {
            switch (RendContext.FbWCtrl.fb_packmode)
            {
                case 0:
                case 3:
                    pixelConstants.DitherDivisor[0] = pixelConstants.DitherDivisor[1] = pixelConstants.DitherDivisor[2] = 2f;
                    break;
                case 1:
                    pixelConstants.DitherDivisor[0] = pixelConstants.DitherDivisor[2] = 2f;
                    pixelConstants.DitherDivisor[1] = 4f;
                    break;
                case 2:
                    pixelConstants.DitherDivisor[0] = pixelConstants.DitherDivisor[1] = pixelConstants.DitherDivisor[2] = 1f;
                    break;
                default:
                    break;
            }
            pixelConstants.DitherDivisor[3] = 1f;
        }
        UploadMapped(_pxlConstants!, &pixelConstants, sizeof(PixelConstants));
        nint* buffers = stackalloc nint[2] { _pxlConstants?.NativePointer ?? 0, PxlPolyConstants?.NativePointer ?? 0 };
        PvrDx11Bindings.SetPixelBuffers(DeviceContext, 0, 2, buffers);
    }

    internal override bool Render()
    {
        ResetContextState();
        bool isRtt = RendContext.IsRtt;
        if (!isRtt)
        {
            Resize((int)RendContext.FramebufferWidth, (int)RendContext.FramebufferHeight);
            DeviceContext.BindRenderTarget(FbRenderTarget, DepthTexView);
            DeviceContext.ClearDepthStencilView(DepthTexView, DepthStencilClearFlags.Depth | DepthStencilClearFlags.Stencil, 0f, 0);
            if (RendContext.ClearFramebuffer)
            {
                Span<float> colors = stackalloc float[4];
                HostContext.Module.Registers.VO_BORDER_COL.GetRGBColor(colors);
                colors[3] = 1f;
                DeviceContext.ClearRenderTargetView(FbRenderTarget, new Color4(colors[0], colors[1], colors[2], colors[3]));
            }
        }

        ConfigVertexShader();
        DeviceContext.IASetInputLayout(MainInputLayout);
        N2Helper.ResetCache();
        UploadGeometryBuffers();
        UpdateFogTexture();
        UpdatePaletteTexture();
        SetupPixelShaderConstants();
        DrawStrips();

        if (isRtt)
            ReadRttRenderTarget(RendContext.FbWSof1 & HostContext.Module.VramMask);
        else if (HostContext.Module.EmulateFramebuffer)
            WriteFramebufferToVRAM();
        else
        {
            AspectRatio = PvrTransformMatrix.GetOutputFramebufferAspectRatio(HostContext.Module, HostContext.DisplaySettings);
            DeviceContext.BindRenderTarget(HostContext.RenderTarget, null);
            DisplayFramebuffer();
            DrawOSD();
            RenderVideoRouting();
            HostContext.SetFrameRendered();
            FrameRendered = true;
            FrameRenderedOnce = true;
            ClearLastFrame = false;
        }
        return !isRtt;
    }

    protected void DisplayFramebuffer()
    {
        DeviceContext.RSSetViewport(new Viewport(0, 0, HostContext.DisplaySettings.Width, HostContext.DisplaySettings.Height, 0f, 1f));
        DeviceContext.RSSetScissorRect(new RawRect(0, 0, HostContext.DisplaySettings.Width, HostContext.DisplaySettings.Height));
        Span<float> colors = stackalloc float[4];
        HostContext.Module.Registers.VO_BORDER_COL.GetRGBColor(colors);
        colors[3] = 1f;
        DeviceContext.ClearRenderTargetView(HostContext.RenderTarget, new Color4(colors[0], colors[1], colors[2], colors[3]));

        PvrTransformMatrix.GetVideoShift(HostContext.Module, out float shiftX, out float shiftY);
        shiftX *= 2f / Width;
        shiftY *= -2f / Height;

        int outWidth = HostContext.DisplaySettings.Width;
        int outHeight = HostContext.DisplaySettings.Height;
        float renderAR = AspectRatio;
        if (HostContext.Module.Rotate90)
        {
            (outWidth, outHeight) = (outHeight, outWidth);
            (shiftX, shiftY) = (shiftY, shiftX);
            renderAR = 1f / renderAR;
        }
        int dy = 0;
        int dx = 0;
        PvrTransformMatrix.GetWindowboxDimensions(HostContext.Module, outWidth, outHeight, renderAR, ref dx, ref dy, false);

        float x = dx;
        float y = dy;
        float w = outWidth - 2 * dx;
        float h = outHeight - 2 * dy;
        x = x * 2f / outWidth - 1f;
        w *= 2f / outWidth;
        y = y * 2f / outHeight - 1f;
        h *= 2f / outHeight;
        x += shiftX;
        y += shiftY;
        DeviceContext.OMSetBlendState(BlendStates.GetState(false, 0, 0, false, false), null, uint.MaxValue);
        _quad!.Draw(FbTextureView, Samplers.GetSampler(HostContext.Module.LinearInterpolation), null, x, y, w, h, HostContext.Module.Rotate90);
    }

    protected void SetCullMode(int mode)
    {
        ID3D11RasterizerState? rasterizer;
        switch (mode)
        {
            case 0:
            case 1:
            default:
                rasterizer = _rasterCullNone;
                break;
            case 2:
                rasterizer = _rasterCullFront;
                break;
            case 3:
                rasterizer = _rasterCullBack;
                break;
        }
        DeviceContext.RSSetState(rasterizer);
    }

    protected TileClipping SetTileClip(uint tileclip, ref PvrRect clipRect)
    {
        TileClipping clipMode = Matrices.GetTileClip(tileclip, ref clipRect);
        if (clipMode == TileClipping.Outside)
        {
            var rect = new RawRect(clipRect.Origin.X, clipRect.Origin.Y, clipRect.Origin.X + clipRect.Size.X, clipRect.Origin.Y + clipRect.Size.Y);
            DeviceContext.RSSetScissorRect(rect);
        }
        else
        {
            DeviceContext.RSSetScissorRect(ScissorRect);
        }
        return clipMode;
    }

    private void SetRenderState(in PolyParam polygon, uint type, bool sortingEnabled)
    {
        Unsafe.SkipInit(out PixelPolyConstants constants);
        if (polygon.Pcw.Texture != 0 && polygon.Tsp.FilterMode > 1
            && type != ListType_Punch_Through && polygon.Tcw.MipMapped == 1)
        {
            constants.TrilinearAlpha = 0.25f * (polygon.Tsp.MipMapD & 3);
            if (polygon.Tsp.FilterMode == 2)
                constants.TrilinearAlpha = 1f - constants.TrilinearAlpha;
        }
        else
            constants.TrilinearAlpha = 1f;

        bool colorClamp = polygon.Tsp.ColorClamp != 0
            && (RendContext.FogClampMin.full != 0 || RendContext.FogClampMax.full != uint.MaxValue);
        uint fogCtrl = HostContext.Module.Fog ? polygon.Tsp.FogCtrl : 2u;
        PvrRect clipRect = default;
        TileClipping clipMode = SetTileClip(polygon.TileClip, ref clipRect);
        var texture = (PvrDx11Texture?)polygon.Texture;
        int gpuPalette = texture == null || !texture.GpuPalette ? 0 : (int)(polygon.Tsp.FilterMode + 1);
        if (gpuPalette != 0)
        {
            if (HostContext.Module.TextureFiltering == 1)
                gpuPalette = 1;
            else if (HostContext.Module.TextureFiltering == 2)
                gpuPalette = 2;
        }

        DeviceContext.VSSetShader(_shaders.GetVertexShader(polygon.Pcw.Gouraud != 0, polygon.IsNaomi2()));
        DeviceContext.PSSetShader(_shaders.GetShader(
            polygon.Pcw.Texture != 0,
            polygon.Tsp.UseAlpha != 0,
            polygon.Tsp.IgnoreTexA != 0 || polygon.Tcw.PixelFmt == (uint)PixelFormat.Pixel565,
            polygon.Tsp.ShadInstr,
            polygon.Pcw.Offset != 0,
            fogCtrl,
            polygon.Tcw.PixelFmt == (uint)PixelFormat.PixelBumpMap,
            colorClamp,
            constants.TrilinearAlpha != 1f,
            gpuPalette,
            polygon.Pcw.Gouraud != 0,
            type == ListType_Punch_Through,
            clipMode == TileClipping.Inside,
            Dithering));

        if (gpuPalette != 0)
        {
            if (polygon.Tcw.PixelFmt == (uint)PixelFormat.PixelPal4)
                constants.PaletteIndex = polygon.Tcw.PalSelect << 4;
            else
                constants.PaletteIndex = (polygon.Tcw.PalSelect >> 4) << 8;
        }

        if (clipMode == TileClipping.Inside)
        {
            constants.ClipTest[0] = clipRect.Origin.X;
            constants.ClipTest[1] = clipRect.Origin.Y;
            constants.ClipTest[2] = clipRect.BottomRight().X;
            constants.ClipTest[3] = clipRect.BottomRight().Y;
        }
        if (constants.TrilinearAlpha != 1f || gpuPalette != 0 || clipMode == TileClipping.Inside)
            UploadMapped(PxlPolyConstants!, &constants, sizeof(PixelPolyConstants));

        if (texture != null)
        {
            DeviceContext.BindPixelResource(0, texture.TextureView);
            bool linearFiltering;
            if (gpuPalette != 0)
                linearFiltering = false;
            else if (HostContext.Module.TextureFiltering == 0)
                linearFiltering = polygon.Tsp.FilterMode != 0;
            else if (HostContext.Module.TextureFiltering == 1)
                linearFiltering = false;
            else
                linearFiltering = true;
            ID3D11SamplerState? sampler = Samplers.GetSampler(linearFiltering, polygon.Tsp.ClampU != 0,
                polygon.Tsp.ClampV != 0, polygon.Tsp.FlipU != 0, polygon.Tsp.FlipV != 0, type == ListType_Punch_Through);
            DeviceContext.PSSetSampler(0, sampler);
        }
        DeviceContext.OMSetBlendState(BlendStates.GetState(true, (int)polygon.Tsp.SrcInstr, (int)polygon.Tsp.DstInstr), null, uint.MaxValue);
        SetCullMode((int)polygon.Isp.CullMode);
        int zfunc;
        if (type == ListType_Punch_Through || (type == ListType_Translucent && sortingEnabled))
            zfunc = 6;
        else
            zfunc = (int)polygon.Isp.DepthMode;

        bool zwriteEnable;
        if (sortingEnabled)
            zwriteEnable = false;
        else
        {
            if (type == ListType_Punch_Through)
                zwriteEnable = true;
            else
                zwriteEnable = polygon.Isp.ZWriteDis == 0;
        }
        uint stencil = polygon.Pcw.Shadow != 0 ? 0x80u : 0;
        DeviceContext.OMSetDepthStencilState(DepthStencilStates.GetState(true, zwriteEnable, zfunc, HostContext.Module.ModifierVolumes), stencil);
        if (polygon.IsNaomi2())
            N2Helper.SetConstants(in polygon, 0, RendContext);
    }

    private void DrawList(IReadOnlyList<PolyParam> polygons, int first, int count, uint type, bool sortingEnabled)
    {
        if (count == 0)
            return;
        DeviceContext.IASetPrimitiveTopology(PrimitiveTopology.TriangleStrip);
        int index = first;
        while (count-- > 0)
        {
            PolyParam polygon = polygons[index];
            if (polygon.Count > 2)
            {
                if ((type == ListType_Opaque || (type == ListType_Translucent && !sortingEnabled)) && polygon.Isp.DepthMode == 0)
                {
                    index++;
                    continue;
                }
                SetRenderState(in polygon, type, sortingEnabled);
                DeviceContext.DrawIndexed(polygon.Count, polygon.First, 0);
            }
            index++;
        }
    }

    private void DrawSorted(int first, int count, bool multipass)
    {
        if (count == 0)
            return;
        DeviceContext.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);
        int end = first + count;
        for (int p = first; p < end; p++)
        {
            SortedTriangle triangle = RendContext.SortedTriangles[p];
            PolyParam polygon = RendContext.GlobalParamTr[(int)triangle.PolyIndex];
            SetRenderState(in polygon, ListType_Translucent, true);
            DeviceContext.DrawIndexed(triangle.Count, triangle.First, 0);
        }
        if (multipass && HostContext.Module.TranslucentPolygonDepthMask)
        {
            DeviceContext.OMSetBlendState(BlendStates.GetState(false, 0, 0, true), null, uint.MaxValue);
            DeviceContext.VSSetShader(_shaders.GetVertexShader(true, HostContext.Module.IsGeometryEnabled));
            DeviceContext.PSSetShader(_shaders.GetShader(
                false, false, false, 0, false, 2, false, false, false, 0, true, false, false, false));
            DeviceContext.OMSetDepthStencilState(DepthStencilStates.GetState(true, true, 6, false), 0);
            DeviceContext.RSSetScissorRect(ScissorRect);

            for (int p = first; p < end; p++)
            {
                SortedTriangle triangle = RendContext.SortedTriangles[p];
                PolyParam polygon = RendContext.GlobalParamTr[(int)triangle.PolyIndex];
                if (polygon.Isp.ZWriteDis == 0)
                {
                    SetCullMode((int)polygon.Isp.CullMode);
                    DeviceContext.DrawIndexed(triangle.Count, triangle.First, 0);
                }
            }
        }
    }

    private void DrawModVols(int first, int count)
    {
        if (count == 0 || RendContext.ModTrig.Count == 0 || !HostContext.Module.ModifierVolumes)
            return;
        DeviceContext.IASetInputLayout(ModVolInputLayout);
        DeviceContext.BindVertexBuffer(0, ModvolBuffer, 3 * sizeof(float), 0);
        DeviceContext.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);
        DeviceContext.OMSetBlendState(BlendStates.GetState(false, 0, 0, true), null, uint.MaxValue);
        DeviceContext.PSSetShader(_shaders.GetModVolShader());
        SetCullMode(0);

        int modBase = -1;
        int curMVMat = -1;
        int curProjMat = -1;
        for (int cmv = 0; cmv < count; cmv++)
        {
            ModifierVolumeParam param = RendContext.GlobalParamMvo[first + cmv];
            uint mvMode = param.Isp.DepthMode;
            if (modBase == -1)
                modBase = (int)param.First;

            if (param.IsNaomi2() && (param.MvMatrix != curMVMat || param.ProjMatrix != curProjMat))
            {
                curMVMat = param.MvMatrix;
                curProjMat = param.ProjMatrix;
                Span<N2Matrix> matrices = CollectionsMarshal.AsSpan(RendContext.Matrices);
                fixed (float* mvMatrix = matrices[param.MvMatrix].Mat)
                fixed (float* projMatrix = matrices[param.ProjMatrix].Mat)
                    N2Helper.SetConstants(mvMatrix, projMatrix);
            }
            DeviceContext.VSSetShader(_shaders.GetMVVertexShader(param.IsNaomi2()));
            if (param.Isp.VolumeLast == 0 && mvMode > 0)
                DeviceContext.OMSetDepthStencilState(DepthStencilStates.GetMVState(Or), 2);
            else
                DeviceContext.OMSetDepthStencilState(DepthStencilStates.GetMVState(Xor), 0);

            PvrRect clipRect = default;
            SetTileClip(param.TileClip, ref clipRect);
            if (param.Count > 0)
            {
                SetCullMode((int)param.Isp.CullMode);
                DeviceContext.Draw(param.Count * 3, param.First * 3);
            }

            if (mvMode == 1 || mvMode == 2)
            {
                DeviceContext.OMSetDepthStencilState(DepthStencilStates.GetMVState(mvMode == 1 ? Inclusion : Exclusion), 1);
                DeviceContext.Draw((param.First + param.Count - (uint)modBase) * 3, (uint)modBase * 3);
                modBase = -1;
            }
        }
        SetCullMode(0);
        DeviceContext.OMSetBlendState(BlendStates.GetState(true, 4, 5), null, uint.MaxValue);
        DeviceContext.RSSetScissorRect(ScissorRect);
        DeviceContext.OMSetDepthStencilState(DepthStencilStates.GetMVState(Final), 0x81);
        DeviceContext.IASetInputLayout(MainInputLayout);
        DeviceContext.BindVertexBuffer(0, VertexBuffer, (uint)sizeof(TaVertex), 0);
        DeviceContext.IASetIndexBuffer(IndexBuffer, Format.R32_UInt, 0);
        DeviceContext.IASetPrimitiveTopology(PrimitiveTopology.TriangleStrip);
        DeviceContext.VSSetShader(_shaders.GetMVVertexShader(false));
        DeviceContext.DrawIndexed(4, 0, 0);
    }

    private void DrawStrips()
    {
        RenderPass previousPass = default;
        for (int renderPass = 0; renderPass < RendContext.RenderPasses.Count; renderPass++)
        {
            RenderPass currentPass = RendContext.RenderPasses[renderPass];
            uint opCount = currentPass.OpCount - previousPass.OpCount;
            uint ptCount = currentPass.PtCount - previousPass.PtCount;
            uint trCount = currentPass.TrCount - previousPass.TrCount;
            uint mvoCount = currentPass.MvoCount - previousPass.MvoCount;
            PvrRuntime.Log.Debug("Render pass {0} OP {1} PT {2} TR {3} MV {4} autosort {5}",
                renderPass + 1, opCount, ptCount, trCount, mvoCount, currentPass.AutoSort);

            DrawList(RendContext.GlobalParamOp, (int)previousPass.OpCount, (int)opCount, ListType_Opaque, false);
            DrawList(RendContext.GlobalParamPt, (int)previousPass.PtCount, (int)ptCount, ListType_Punch_Through, false);
            DrawModVols((int)previousPass.MvoCount, (int)mvoCount);
            if (currentPass.AutoSort)
            {
                if (!HostContext.Module.PerStripSorting)
                    DrawSorted((int)previousPass.SortedTrCount, (int)(currentPass.SortedTrCount - previousPass.SortedTrCount),
                        renderPass < RendContext.RenderPasses.Count - 1);
                else
                    DrawList(RendContext.GlobalParamTr, (int)previousPass.TrCount, (int)trCount, ListType_Translucent, true);
            }
            else
            {
                DrawList(RendContext.GlobalParamTr, (int)previousPass.TrCount, (int)trCount, ListType_Translucent, false);
            }
            previousPass = currentPass;
        }
    }

    internal override bool RenderLastFrame()
    {
        if (!FrameRenderedOnce || ClearLastFrame)
            return false;
        DisplayFramebuffer();
        return true;
    }

    internal override void RenderFramebuffer(in PvrFramebufferInfo info)
    {
        RendContext = null!;
        using var pixels = new PvrPixelBuffer<uint>();
        int width;
        int height;
        if (info.ReadControl.fb_enable == 0 || info.VideoControl.blank_video == 1)
        {
            width = height = 1;
            pixels.Init((uint)width, (uint)height, false);
            byte* p = (byte*)pixels.Data(0, 0);
            p[0] = (byte)info.VideoBorderColor._blue;
            p[1] = (byte)info.VideoBorderColor._green;
            p[2] = (byte)info.VideoBorderColor._red;
            p[3] = 255;
        }
        else
        {
            PvrTextureCache.ReadFramebuffer<PvrBgraPacker>(HostContext.Module, in info, pixels, out width, out height);
        }

        if (_dcfbTexture != null)
        {
            Texture2DDescription desc = _dcfbTexture.Description;
            if ((int)desc.Width != width || (int)desc.Height != height)
            {
                Reset(ref _dcfbTexture);
                Reset(ref _dcfbTextureView);
            }
        }
        if (_dcfbTexture == null)
        {
            Texture2DDescription desc = default;
            desc.Width = (uint)width;
            desc.Height = (uint)height;
            desc.ArraySize = 1;
            desc.SampleDescription.Count = 1;
            desc.Usage = ResourceUsage.Default;
            desc.BindFlags = BindFlags.ShaderResource;
            desc.Format = Format.B8G8R8A8_UNorm;
            desc.MipLevels = 1;

            var result = Device.CreateTexture2D(desc, out _dcfbTexture);
            if (result.Failure)
                PvrRuntime.Log.Warn("DC Framebuffer texture creation failed");
            ShaderResourceViewDescription viewDesc = default;
            viewDesc.Format = desc.Format;
            viewDesc.ViewDimension = ShaderResourceViewDimension.Texture2D;
            viewDesc.Texture2D.MipLevels = 1;
            result = Device.CreateShaderResourceView(_dcfbTexture, viewDesc, out _dcfbTextureView);
            if (result.Failure)
                PvrRuntime.Log.Warn("DC Framebuffer texture view creation failed");
        }
        DeviceContext.UpdateSubresource(_dcfbTexture, 0, null, (nint)pixels.Data(), (uint)(width * sizeof(uint)), (uint)(width * sizeof(uint) * height));
        DeviceContext.BindPixelResource(0, null);
        Resize(width, height);
        DeviceContext.BindRenderTarget(FbRenderTarget, null);
        Span<float> colors = stackalloc float[4];
        info.VideoBorderColor.GetRGBColor(colors);
        colors[3] = 1f;
        DeviceContext.ClearRenderTargetView(FbRenderTarget, new Color4(colors[0], colors[1], colors[2], colors[3]));
        DeviceContext.RSSetViewport(new Viewport(0, 0, Width, Height, 0f, 1f));
        DeviceContext.RSSetScissorRect(new RawRect(0, 0, (int)Width, (int)Height));
        DeviceContext.OMSetBlendState(BlendStates.GetState(false), null, uint.MaxValue);
        DeviceContext.GSSetShader(null);
        DeviceContext.HSSetShader(null);
        DeviceContext.DSSetShader(null);
        DeviceContext.CSSetShader(null);
        _quad!.Draw(_dcfbTextureView, Samplers.GetSampler(true));

        AspectRatio = PvrTransformMatrix.GetDcFramebufferAspectRatio(HostContext.Module);
        DeviceContext.BindRenderTarget(HostContext.RenderTarget, null);
        DisplayFramebuffer();
        DrawOSD();
        RenderVideoRouting();
        HostContext.SetFrameRendered();
        FrameRendered = true;
        FrameRenderedOnce = true;
        ClearLastFrame = false;
    }

    private void SetBaseScissor()
    {
        PvrRect scissor = Matrices.GetBaseScissor();
        ScissorRect = new RawRect(scissor.Origin.X, scissor.Origin.Y, scissor.Origin.X + scissor.Size.X, scissor.Origin.Y + scissor.Size.Y);
        DeviceContext.RSSetScissorRect(ScissorRect);
    }

    private void PrepareRttRenderTarget(uint texAddress)
    {
        uint fbw = RendContext.FramebufferWidth;
        uint fbh = RendContext.FramebufferHeight;
        PvrRuntime.Log.Debug("RTT packmode={0} stride={1} - {2} x {3} @ {4:x6}",
            RendContext.FbWCtrl.fb_packmode, RendContext.FbWLineStride * 8, fbw, fbh, texAddress);

        CreateTexAndRenderTarget(ref _rttTexture, ref RttRenderTarget, (int)fbw, (int)fbh);
        CreateDepthTexAndView(ref _rttDepthTex, ref _rttDepthTexView, (int)fbw, (int)fbh);
        DeviceContext.ClearDepthStencilView(_rttDepthTexView, DepthStencilClearFlags.Depth | DepthStencilClearFlags.Stencil, 0f, 0);
        DeviceContext.BindRenderTarget(RttRenderTarget, _rttDepthTexView);
        DeviceContext.RSSetViewport(new Viewport(0, 0, fbw, fbh, 0f, 1f));
        SetRTTSize((int)fbw, (int)fbh);
    }

    protected void ReadRttRenderTarget(uint texAddress)
    {
        uint w = RendContext.FramebufferWidth;
        uint h = RendContext.FramebufferHeight;
        if (HostContext.Module.RenderToTextureBuffer)
        {
            Texture2DDescription desc = _rttTexture!.Description;
            desc.Usage = ResourceUsage.Staging;
            desc.BindFlags = 0;
            desc.Format = Format.B8G8R8A8_UNorm;
            desc.CPUAccessFlags = CpuAccessFlags.Read;

            if (!EnsureVramReadbackTexture(ref _rttReadbackTexture, desc))
                return;
            var stagingTex = _rttReadbackTexture!;
            {
                DeviceContext.CopyResource(stagingTex, _rttTexture);

                using var pixels = new PvrPixelBuffer<uint>();
                pixels.Init(w, h);
                byte* p = (byte*)pixels.Data();
                var result = DeviceContext.Map(stagingTex, 0, MapMode.Read, MapFlags.None, out MappedSubresource mapped);
                if (result.Failure)
                {
                    PvrRuntime.Log.Warn("Failed to map staging RTT texture");
                    return;
                }
                try
                {
                    uint pitch = w * sizeof(uint);
                    if (pitch == mapped.RowPitch)
                        Buffer.MemoryCopy((void*)mapped.DataPointer, p, pitch * h, pitch * h);
                    else
                    {
                        byte* src = (byte*)mapped.DataPointer;
                        for (uint y = 0; y < h; y++)
                        {
                            Buffer.MemoryCopy(src, p, pitch, pitch);
                            p += pitch;
                            src += mapped.RowPitch;
                        }
                    }
                }
                finally
                {
                    DeviceContext.Unmap(stagingTex, 0);
                }
                ushort* dst = (ushort*)(HostContext.Module.VramPointer + texAddress);
                PvrTextureCache.WriteTextureToVram(HostContext.Module, w, h, (byte*)pixels.Data(), dst, RendContext.FbWCtrl,
                    RendContext.FbWLineStride * 8, RendContext.FbClip, 2, 1, 0, 3);
            }
        }
        else
        {
            PvrTransformMatrix.GetPvrFramebufferSize(HostContext.Module, RendContext, out int wpo2, out int hpo2);
            if (wpo2 <= 1024 && hpo2 <= 1024)
            {
                PvrDx11Texture texture = _texCache.GetRenderToTexture(texAddress, RendContext.FbWCtrl.fb_packmode, (uint)wpo2, (uint)hpo2);
                Reset(ref texture.Texture);
                texture.Texture = _rttTexture;
                _rttTexture = null;
                Reset(ref RttRenderTarget);
                Reset(ref texture.TextureView);
                ShaderResourceViewDescription viewDesc = default;
                viewDesc.Format = Format.B8G8R8A8_UNorm;
                viewDesc.ViewDimension = ShaderResourceViewDimension.Texture2D;
                viewDesc.Texture2D.MipLevels = 1;
                Device.CreateShaderResourceView(texture.Texture, viewDesc, out texture.TextureView);

                texture.Dirty = 0;
                texture.UnprotectVram();
            }
        }
    }

    protected void UpdatePaletteTexture()
    {
        if (UpdatePalette)
        {
            UpdatePalette = false;
            fixed (uint* palette = HostContext.TexturePalette.Palette32Ram)
                DeviceContext.UpdateSubresource(_paletteTexture, 0, null, (nint)palette, 32 * sizeof(uint), 32 * sizeof(uint) * 32);
        }
        DeviceContext.BindPixelResource(1, _paletteTextureView);
        DeviceContext.PSSetSampler(1, Samplers.GetSampler(false));
    }

    protected void UpdateFogTexture()
    {
        if (!HostContext.Module.Fog)
            return;
        if (UpdateFogTable)
        {
            UpdateFogTable = false;
            byte* buffer = stackalloc byte[256];
            PvrTextureCache.MakeFogTexture(HostContext.Module, buffer);
            DeviceContext.UpdateSubresource(_fogTexture, 0, null, (nint)buffer, 128, 128 * 2);
        }
        DeviceContext.BindPixelResource(2, _fogTextureView);
        DeviceContext.PSSetSampler(2, Samplers.GetSampler(true));
    }

    protected void DrawOSD()
    {
        HostContext.SetOverlay(true);
        try
        {
            if (HostContext.Module.Overlay.Frontend is { } frontend)
                frontend.DrawOsd();
            else
                HostContext.EndImGuiFrame(0);
        }
        finally
        {
            HostContext.SetOverlay(false);
        }
    }

    protected void WriteFramebufferToVRAM()
    {
        uint width = (uint)RendContext.GlobClip.X;
        uint height = (uint)RendContext.GlobClip.Y;
        PvrTransformMatrix.GetWriteFramebufferToVramParams(RendContext, out PvrInt2 scaledSize, out PvrRect finalClip);
        ID3D11Texture2D? fbTexture = FbTex;

        if (scaledSize.X != (int)width || scaledSize.Y != (int)height)
        {
            uint scaledW = (uint)scaledSize.X;
            uint scaledH = (uint)scaledSize.Y;
            if (_fbScaledTexture != null)
            {
                Texture2DDescription scaledDesc = _fbScaledTexture.Description;
                if (scaledDesc.Width != scaledW || scaledDesc.Height != scaledH)
                {
                    Reset(ref _fbScaledTexture);
                    Reset(ref _fbScaledTextureView);
                    Reset(ref _fbScaledRenderTarget);
                }
            }
            if (_fbScaledTexture == null)
            {
                CreateTexAndRenderTarget(ref _fbScaledTexture, ref _fbScaledRenderTarget, (int)scaledW, (int)scaledH);
                ShaderResourceViewDescription viewDesc = default;
                viewDesc.Format = Format.B8G8R8A8_UNorm;
                viewDesc.ViewDimension = ShaderResourceViewDimension.Texture2D;
                viewDesc.Texture2D.MipLevels = 1;
                Device.CreateShaderResourceView(_fbScaledTexture, viewDesc, out _fbScaledTextureView);
            }

            DeviceContext.BindRenderTarget(_fbScaledRenderTarget, null);
            DeviceContext.RSSetViewport(new Viewport(0, 0, scaledW, scaledH, 0f, 1f));
            DeviceContext.OMSetBlendState(BlendStates.GetState(false), null, uint.MaxValue);
            _quad!.Draw(FbTextureView, Samplers.GetSampler(true));

            width = scaledW;
            height = scaledH;
            fbTexture = _fbScaledTexture;
        }
        uint texAddress = RendContext.FbWSof1 & HostContext.Module.VramMask;
        uint lineStride = RendContext.FbWLineStride * 8;

        Texture2DDescription desc = fbTexture!.Description;
        desc.Usage = ResourceUsage.Staging;
        desc.BindFlags = 0;
        desc.Format = Format.B8G8R8A8_UNorm;
        desc.CPUAccessFlags = CpuAccessFlags.Read;

        if (!EnsureVramReadbackTexture(ref _framebufferReadbackTexture, desc))
            return;
        var stagingTex = _framebufferReadbackTexture!;
        {
            DeviceContext.CopyResource(stagingTex, fbTexture);

            using var pixels = new PvrPixelBuffer<uint>();
            pixels.Init(width, height);
            byte* p = (byte*)pixels.Data();
            var result = DeviceContext.Map(stagingTex, 0, MapMode.Read, MapFlags.None, out MappedSubresource mapped);
            if (result.Failure)
            {
                PvrRuntime.Log.Warn("Failed to map staging RTT texture");
                return;
            }
            try
            {
                uint pitch = width * sizeof(uint);
                if (pitch == mapped.RowPitch)
                    Buffer.MemoryCopy((void*)mapped.DataPointer, p, pitch * height, pitch * height);
                else
                {
                    byte* src = (byte*)mapped.DataPointer;
                    for (uint y = 0; y < height; y++)
                    {
                        Buffer.MemoryCopy(src, p, pitch, pitch);
                        p += pitch;
                        src += mapped.RowPitch;
                    }
                }
            }
            finally
            {
                DeviceContext.Unmap(stagingTex, 0);
            }

            PvrTextureCache.WriteFramebuffer(HostContext.Module, width, height, (byte*)pixels.Data(), texAddress, RendContext.FbWCtrl,
                lineStride, finalClip, 2, 1, 0, 3);
        }
    }

    private bool EnsureVramReadbackTexture(ref ID3D11Texture2D? texture, Texture2DDescription description)
    {
        if (texture is not null && texture.Description.Equals(description))
            return true;
        Reset(ref texture);
        var result = Device.CreateTexture2D(description, out texture);
        if (result.Success && texture is not null)
            return true;
        Reset(ref texture);
        PvrRuntime.Log.Warn("Staging RTT texture creation failed");
        return false;
    }

    internal override bool GetLastFrame(List<byte> data, ref int width, ref int height)
    {
        if (!FrameRenderedOnce)
            return false;
        (width, height) = CaptureDimensions(width, height);
        return ReadScreenshot(data, width, height);
    }

    private (int Width, int Height) CaptureDimensions(int width, int height)
    {
        if (width != 0)
            height = (int)(width / AspectRatio);
        else if (height != 0)
            width = (int)(AspectRatio * height);
        else
        {
            width = (int)Width;
            height = (int)Height;
            if (HostContext.Module.Rotate90)
                (width, height) = (height, width);
            int w = (int)(AspectRatio * height);
            if (width > w)
                height = (int)(width / AspectRatio);
            else
                width = w;
        }

        return (width, height);
    }

    private bool ReadScreenshot(List<byte> data, int width, int height)
    {
        if (!TryMapFrame(width, height, out MappedSubresource mapped))
            return false;

        try
        {
            byte* src = (byte*)mapped.DataPointer;
            for (int y = 0; y < height; y++)
            {
                byte* p = src + y * mapped.RowPitch;
                for (int x = 0; x < width; x++, p += 4)
                {
                    data.Add(p[2]);
                    data.Add(p[1]);
                    data.Add(p[0]);
                }
            }
        }
        finally
        {
            DeviceContext.Unmap(_captureStagingTexture!, 0);
        }
        return true;
    }

    internal byte[]? ReadVideoFrame(out int width, out int height, Func<int, byte[]>? getDestination = null)
    {
        (width, height) = CaptureDimensions(0, 0);
        if (!FrameRenderedOnce || !TryMapFrame(width, height, out MappedSubresource mapped))
            return null;

        try
        {
            return CopyMappedFrame(mapped, width, height, getDestination);
        }
        finally
        {
            DeviceContext.Unmap(_captureStagingTexture!, 0);
        }
    }

    private static byte[] CopyMappedFrame(in MappedSubresource mapped, int width, int height,
        Func<int, byte[]>? getDestination)
    {
        int pitch = checked(width * sizeof(uint));
        int byteCount = checked(pitch * height);
        byte[] pixels = getDestination?.Invoke(byteCount) ?? GC.AllocateUninitializedArray<byte>(byteCount);
        ArgumentOutOfRangeException.ThrowIfLessThan(pixels.Length, byteCount);
        for (int row = 0; row < height; row++)
        {
            var source = new ReadOnlySpan<uint>((byte*)mapped.DataPointer + row * mapped.RowPitch, width);
            var destination = MemoryMarshal.Cast<byte, uint>(pixels.AsSpan(row * pitch, pitch));
            for (int column = 0; column < width; column++)
                destination[column] = source[column] | 0xff000000u;
        }
        return pixels;
    }

    internal int PendingFrameReadbacks => _frameReadbackCount;
    internal bool IsFrameReadbackQueueFull => _frameReadbackCount == _frameReadbacks.Length;

    internal bool EnqueueFrameReadback(long sequence, TimeSpan timestamp)
    {
        if (!FrameRenderedOnce || _frameReadbackCount == _frameReadbacks.Length)
            return false;
        var (width, height) = CaptureDimensions(0, 0);
        if (!EnsureCaptureTextures(width, height)) return false;
        var slot = _frameReadbacks[(_frameReadbackHead + _frameReadbackCount) % _frameReadbacks.Length];
        bool queued = false;
        try
        {
            var description = _captureStagingTexture!.Description;
            if (slot.Texture is not null && !slot.Texture.Description.Equals(description))
                slot.Dispose();
            if (slot.Texture is null)
                Device.CreateTexture2D(description, out slot.Texture).CheckError();
            slot.Completion ??= Device.CreateQuery(QueryType.Event);
            CopyCaptureToStaging(slot.Texture!, width, height);
            DeviceContext.End(slot.Completion);
            DeviceContext.Flush();
            slot.Width = width;
            slot.Height = height;
            slot.Sequence = sequence;
            slot.Timestamp = timestamp;
            _frameReadbackCount++;
            queued = true;
            return true;
        }
        finally { if (!queued) slot.Dispose(); }
    }

    internal byte[]? ReadQueuedVideoFrame(out int width, out int height, out long sequence,
        out TimeSpan timestamp, Func<int, byte[]>? getDestination = null, bool wait = false)
    {
        width = height = 0;
        sequence = 0;
        timestamp = default;
        if (_frameReadbackCount == 0) return null;
        var slot = _frameReadbacks[_frameReadbackHead];
        width = slot.Width;
        height = slot.Height;
        sequence = slot.Sequence;
        timestamp = slot.Timestamp;
        if (!wait)
        {
            var ready = DeviceContext.GetData(slot.Completion!, nint.Zero, 0, AsyncGetDataFlags.DoNotFlush);
            ready.CheckError();
            if (ready.Code != 0) return null;
        }
        var result = DeviceContext.Map(slot.Texture!, 0, MapMode.Read,
            wait ? MapFlags.None : MapFlags.DoNotWait, out MappedSubresource mapped);
        if (result == Vortice.DXGI.ResultCode.WasStillDrawing) return null;
        result.CheckError();
        byte[] pixels;
        try { pixels = CopyMappedFrame(mapped, width, height, getDestination); }
        finally { DeviceContext.Unmap(slot.Texture!, 0); }
        _frameReadbackHead = (_frameReadbackHead + 1) % _frameReadbacks.Length;
        _frameReadbackCount--;
        return pixels;
    }

    internal void InvalidateFrameReadbacks()
    {
        _frameReadbackHead = _frameReadbackCount = 0;
        try { _frameReadbacks[0].Dispose(); }
        finally { _frameReadbacks[1].Dispose(); }
    }

    internal bool TryPresentSharedFrame(Func<nint, int, int, bool> present)
        => TryPresentSharedFrame(offer => present(offer.SharedHandle, offer.Width, offer.Height), false);

    internal bool TryPresentSharedFrame(Func<PvrD3D11FrameOffer, bool> present, bool keyedTransfer = true)
    {
        (int width, int height) = CaptureDimensions(0, 0);
        if (!FrameRenderedOnce) return false;
        int first = keyedTransfer ? _nextSharedCapture : 0;
        for (int attempt = 0; attempt < (keyedTransfer ? _sharedCaptures.Length : 1); attempt++)
        {
            int index = (first + attempt) % _sharedCaptures.Length;
            var slot = _sharedCaptures[index];
            if (!EnsureSharedCapture(slot, width, height) || !AcquireShared(slot, 0))
                continue;
            _nextSharedCapture = (index + 1) % _sharedCaptures.Length;
            bool published = false;
            try
            {
                DrawCaptureTexture(slot.Target!, width, height);
                DeviceContext.Flush();
                Volatile.Write(ref slot.ConsumerAcquired, false);
                slot.Mutex!.ReleaseSync(keyedTransfer ? 1UL : 0UL);
                published = true;
                try
                {
                    return present(new(slot.Handle, width, height, index, slot.Generation,
                        keyedTransfer ? 1UL : 0UL, keyedTransfer ? slot.Acquired : null));
                }
                finally
                {
                    if (keyedTransfer && !Volatile.Read(ref slot.ConsumerAcquired))
                    {
                        slot.ReclaimPending = true;
                        if (AcquireShared(slot, 1))
                        {
                            slot.Mutex!.ReleaseSync(0);
                            slot.ReclaimPending = false;
                        }
                    }
                }
            }
            finally { if (!published) slot.Mutex!.ReleaseSync(0); }
        }
        return false;
    }

    private static bool AcquireShared(SharedCaptureSlot slot, ulong key)
    {
        nint pointer = slot.Mutex!.NativePointer;
        var acquire = (delegate* unmanaged[Stdcall]<nint, ulong, uint, int>)(*(nint**)pointer)[8];
        int result = acquire(pointer, key, 0);
        if (result == 0) return true;
        if (result == SharedMutexTimeout) return false;
        if (result == SharedMutexAbandoned)
        {
            slot.Dispose();
            return false;
        }
        Marshal.ThrowExceptionForHR(result);
        throw new COMException(SharedMutexAcquireFailure, result);
    }

    private bool EnsureSharedCapture(SharedCaptureSlot slot, int width, int height)
    {
        if (slot.ReclaimPending)
        {
            if (!AcquireShared(slot, 1)) return false;
            slot.Mutex!.ReleaseSync(0);
            slot.ReclaimPending = false;
        }
        if (slot.Texture is { } texture && texture.Description.Width == width
            && texture.Description.Height == height)
            return true;

        if (slot.Mutex is not null)
        {
            if (!AcquireShared(slot, 0)) return false;
            slot.Mutex!.ReleaseSync(0);
        }
        slot.Dispose();
        bool ready = false;
        try
        {
            CreateTexAndRenderTarget(ref slot.Texture, ref slot.Target,
                width, height, ResourceOptionFlags.SharedKeyedMutex);
            if (slot.Texture is null || slot.Target is null)
                return false;

            using var resource = slot.Texture.QueryInterface<IDXGIResource>();
            slot.Mutex = slot.Texture.QueryInterface<IDXGIKeyedMutex>();
            slot.Handle = resource.SharedHandle;
            slot.Generation = Interlocked.Increment(ref _sharedGeneration);
            ready = slot.Handle != 0;
            return ready;
        }
        finally
        {
            if (!ready)
                slot.Dispose();
        }
    }

    private void ReleaseSharedCapture()
    {
        try { ReleaseSharedCapture(_sharedCaptures[0]); }
        finally { ReleaseSharedCapture(_sharedCaptures[1]); }
    }

    private static void ReleaseSharedCapture(SharedCaptureSlot slot)
    {
        // Release only our references. An importer owns its separate references and
        // must never be awaited here, especially after loss of its device/thread.
        slot.Dispose();
    }

    private bool TryMapFrame(int width, int height, out MappedSubresource mapped)
    {
        mapped = default;
        if (!EnsureCaptureTextures(width, height))
            return false;
        CopyCaptureToStaging(_captureStagingTexture!, width, height);
        var result = DeviceContext.Map(_captureStagingTexture!, 0, MapMode.Read, MapFlags.None, out mapped);
        if (result.Failure)
            PvrRuntime.Log.Warn("Failed to map staging screenshot texture");
        return result.Success;
    }

    private void CopyCaptureToStaging(ID3D11Texture2D staging, int width, int height)
    {
        if (FbTex is { } source && !HostContext.Module.Rotate90
            && source.Description is var description
            && description.Width == (uint)width && description.Height == (uint)height
            && description.Format == Format.B8G8R8A8_UNorm
            && description.MipLevels == 1 && description.ArraySize == 1
            && description.SampleDescription.Count == 1 && description.SampleDescription.Quality == 0)
            DeviceContext.CopyResource(staging, source);
        else
        {
            DrawCaptureTexture(_captureTarget!, width, height);
            DeviceContext.CopyResource(staging, _captureTexture!);
        }
    }

    private void DrawCaptureTexture(ID3D11RenderTargetView target, int width, int height)
    {
        DeviceContext.ClearRenderTargetView(target, new Color4(0f, 0f, 0f, 0f));
        try
        {
            DeviceContext.BindPixelResource(0, null);
            DeviceContext.BindRenderTarget(target, null);
            DeviceContext.RSSetViewport(new Viewport(0, 0, width, height, 0f, 1f));
            DeviceContext.RSSetScissorRect(new RawRect(0, 0, width, height));
            DeviceContext.OMSetBlendState(BlendStates.GetState(false), null, uint.MaxValue);
            DeviceContext.GSSetShader(null);
            DeviceContext.HSSetShader(null);
            DeviceContext.DSSetShader(null);
            DeviceContext.CSSetShader(null);
            _quad!.Draw(FbTextureView, Samplers.GetSampler(true), null, -1f, -1f, 2f, 2f, HostContext.Module.Rotate90);
        }
        finally
        {
            DeviceContext.BindRenderTarget(HostContext.RenderTarget, null);
        }

    }

    private bool EnsureCaptureTextures(int width, int height)
    {
        if (_captureStagingTexture is not null && _captureWidth == width && _captureHeight == height)
            return true;

        ReleaseCaptureTextures();
        bool ready = false;
        try
        {
            CreateTexAndRenderTarget(ref _captureTexture, ref _captureTarget, width, height);
            if (_captureTexture is null || _captureTarget is null)
                return false;

            Texture2DDescription desc = _captureTexture.Description;
            desc.Usage = ResourceUsage.Staging;
            desc.BindFlags = 0;
            desc.Format = Format.B8G8R8A8_UNorm;
            desc.CPUAccessFlags = CpuAccessFlags.Read;

            var result = Device.CreateTexture2D(desc, out _captureStagingTexture);
            if (result.Failure || _captureStagingTexture is null)
            {
                PvrRuntime.Log.Warn("Staging screenshot texture creation failed");
                return false;
            }
            _captureWidth = width;
            _captureHeight = height;
            ready = true;
            return true;
        }
        finally
        {
            if (!ready)
                ReleaseCaptureTextures();
        }
    }

    private void ReleaseCaptureTextures()
    {
        try { Reset(ref _captureStagingTexture); }
        finally
        {
            try { Reset(ref _captureTarget); }
            finally { Reset(ref _captureTexture); }
        }
    }

    protected void RenderVideoRouting()
    {
#if VIDEO_ROUTING
        if (HostContext.Module.VideoRouting)
        {
            ID3D11RenderTargetView renderTarget = HostContext.RenderTarget!;
            using ID3D11Resource resource = renderTarget.Resource;
            using ID3D11Texture2D backBufferTexture = resource.QueryInterface<ID3D11Texture2D>();

            if (HostContext.Module.VideoRoutingScale)
            {
                Texture2DDescription backBufferDesc = backBufferTexture.Description;
                Texture2DDescription vrsDesc = _vrStagingTexture?.Description ?? default;
                if (_vrStagingTexture == null || backBufferDesc.Width != vrsDesc.Width || backBufferDesc.Height != vrsDesc.Height)
                {
                    Reset(ref _vrStagingTexture);
                    Reset(ref _vrStagingTextureSRV);

                    Texture2DDescription srvDesc = backBufferDesc;
                    srvDesc.BindFlags = BindFlags.ShaderResource;
                    srvDesc.Usage = ResourceUsage.Default;
                    Device.CreateTexture2D(srvDesc, out _vrStagingTexture);

                    ShaderResourceViewDescription viewDesc = default;
                    viewDesc.Format = Format.B8G8R8A8_UNorm;
                    viewDesc.ViewDimension = ShaderResourceViewDimension.Texture2D;
                    viewDesc.Texture2D.MipLevels = 1;
                    Device.CreateShaderResourceView(_vrStagingTexture, viewDesc, out _vrStagingTextureSRV);
                }

                Texture2DDescription vrscDesc = _vrScaledTexture?.Description ?? default;
                int targetWidth = HostContext.Module.VideoRoutingVRes * HostContext.DisplaySettings.Width / HostContext.DisplaySettings.Height;
                if (_vrScaledTexture == null || (int)vrscDesc.Height != HostContext.Module.VideoRoutingVRes)
                {
                    Reset(ref _vrScaledTexture);
                    Reset(ref _vrScaledRenderTarget);
                    CreateTexAndRenderTarget(ref _vrScaledTexture, ref _vrScaledRenderTarget,
                        targetWidth, HostContext.Module.VideoRoutingVRes);
                }
                var viewport = new Viewport(0, 0, targetWidth, HostContext.Module.VideoRoutingVRes, 0f, 1f);

                DeviceContext.BindRenderTarget(_vrScaledRenderTarget, null);
                DeviceContext.RSSetViewport(viewport);
                DeviceContext.CopyResource(_vrStagingTexture, backBufferTexture);
                DeviceContext.OMSetBlendState(BlendStates.GetState(false), null, uint.MaxValue);
                _quad!.Draw(_vrStagingTextureSRV, Samplers.GetSampler(true));
                PvrVideoRouting.PublishFrameTexture(_vrScaledTexture);
                DeviceContext.BindRenderTarget(HostContext.RenderTarget, null);
            }
            else
            {
                PvrVideoRouting.PublishFrameTexture(backBufferTexture);
            }
        }
        else
        {
            PvrVideoRouting.TerminateDirectX();
        }
#endif
    }

    internal static PvrRenderBackend Create(PvrDx11Context context) => new PvrDx11Renderer(context);

    private void UploadMapped(ID3D11Buffer buffer, void* source, long size)
    {
        MappedSubresource mapped = DeviceContext.Map(buffer, 0, MapMode.WriteDiscard, MapFlags.None);
        try
        {
            Buffer.MemoryCopy(source, (void*)mapped.DataPointer, size, size);
        }
        finally
        {
            DeviceContext.Unmap(buffer, 0);
        }
    }

    private static void Reset<T>(ref T? resource) where T : class, IDisposable
    {
        resource?.Dispose();
        resource = null;
    }
}
