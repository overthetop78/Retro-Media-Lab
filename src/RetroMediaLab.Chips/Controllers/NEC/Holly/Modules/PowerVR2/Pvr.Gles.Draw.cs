using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using System.Runtime.InteropServices;

using static RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PowerVr2Ta;
using static RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PvrTaVertexParser;
using static RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PvrRegisters;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal static unsafe partial class PvrGles
{
    private static readonly uint[] CullModes = [PvrGl.None, PvrGl.None, PvrGl.Front, PvrGl.Back];

    internal static readonly uint[] ZFunction =
    [
        PvrGl.Never, PvrGl.Less, PvrGl.Equal, PvrGl.Lequal, PvrGl.Greater, PvrGl.Notequal,
        PvrGl.Gequal, PvrGl.Always
    ];

    internal static readonly uint[] DstBlendGl =
    [
        PvrGl.Zero, PvrGl.One, PvrGl.SrcColor, PvrGl.OneMinusSrcColor, PvrGl.SrcAlpha,
        PvrGl.OneMinusSrcAlpha, PvrGl.DstAlpha, PvrGl.OneMinusDstAlpha
    ];

    internal static readonly uint[] SrcBlendGl =
    [
        PvrGl.Zero, PvrGl.One, PvrGl.DstColor, PvrGl.OneMinusDstColor, PvrGl.SrcAlpha,
        PvrGl.OneMinusSrcAlpha, PvrGl.DstAlpha, PvrGl.OneMinusDstAlpha
    ];


    internal static void SetCull(uint cullMode)
    {
        PvrGlCache cache = PvrGl.CommandCache;
        if (CullModes[cullMode] == PvrGl.None)
            cache.Disable(PvrGl.CullFaceMode);
        else
        {
            cache.Enable(PvrGl.CullFaceMode);
            cache.CullFace(CullModes[cullMode]);
        }
    }

    private static void SetTextureRepeatMode(uint direction, uint clamp, uint mirror)
    {
        if (clamp != 0)
            PvrGl.CommandCache.TexParameteri(PvrGl.Texture2D, direction, PvrGl.ClampToEdge);
        else
            PvrGl.CommandCache.TexParameteri(PvrGl.Texture2D, direction,
                mirror != 0 ? PvrGl.MirroredRepeat : PvrGl.Repeat);
    }

    private static void SetBaseClipping(PvrGlGraphicsContext graphicsContext)
    {
        PvrGlBaseClipping clipping = graphicsContext.GlesUniforms.BaseClipping;
        if (clipping.Enabled)
        {
            PvrGl.CommandCache.Enable(PvrGl.ScissorTest);
            PvrGl.CommandCache.Scissor(clipping.X, clipping.Y, clipping.Width, clipping.Height);
        }
        else
        {
            PvrGl.CommandCache.Disable(PvrGl.ScissorTest);
        }
    }

    private static TileClipping SetTileClip(PvrGlGraphicsContext graphicsContext, uint tileClip, ref PvrRect rectangle)
    {
        TileClipping mode = graphicsContext.Matrices.GetTileClip(tileClip, ref rectangle);
        if (mode == TileClipping.Outside)
        {
            PvrGl.CommandCache.Enable(PvrGl.ScissorTest);
            PvrGl.CommandCache.Scissor(rectangle.Origin.X, rectangle.Origin.Y, rectangle.Size.X, rectangle.Size.Y);
        }
        else
        {
            SetBaseClipping(graphicsContext);
        }
        return mode;
    }

    private static void SetGpState(PvrGlGraphicsContext graphicsContext, in PolyParam polygon, uint listType, bool sortingEnabled, uint cflip = 0)
    {
        float trilinearAlpha;
        if (polygon.Pcw.Texture != 0 && polygon.Tsp.FilterMode > 1
            && listType != ListType_Punch_Through && polygon.Tcw.MipMapped == 1)
        {
            trilinearAlpha = 0.25f * (polygon.Tsp.MipMapD & 3);
            if (polygon.Tsp.FilterMode == 2)
                trilinearAlpha = 1f - trilinearAlpha;
        }
        else
        {
            trilinearAlpha = 1f;
        }

        RenderContext context = graphicsContext.RenderContext!;
        bool colorClamp = polygon.Tsp.ColorClamp != 0
            && (context.FogClampMin.full != 0 || context.FogClampMax.full != uint.MaxValue);
        uint fogControl = graphicsContext.Module.Fog ? polygon.Tsp.FogCtrl : 2;
        PvrRect clipRect = default;
        TileClipping mode = SetTileClip(graphicsContext, polygon.TileClip, ref clipRect);
        var texture = (PvrGlTextureCacheData?)polygon.Texture;
        int gpuPalette = texture == null || !texture.GpuPalette ? 0 : (int)polygon.Tsp.FilterMode + 1;
        if (gpuPalette != 0)
        {
            if (graphicsContext.Module.TextureFiltering == 1)
                gpuPalette = 1;
            else if (graphicsContext.Module.TextureFiltering == 2)
                gpuPalette = 2;
        }

        PvrGlPipelineShader shader = GetProgram(graphicsContext, listType == ListType_Punch_Through,
            mode == TileClipping.Inside, polygon.Pcw.Texture != 0, polygon.Tsp.UseAlpha != 0, polygon.Tsp.IgnoreTexA != 0,
            polygon.Tsp.ShadInstr, polygon.Pcw.Offset != 0, fogControl, polygon.Pcw.Gouraud != 0,
            polygon.Tcw.PixelFmt == (uint)PixelFormat.PixelBumpMap, colorClamp, trilinearAlpha != 1f,
            gpuPalette, polygon.IsNaomi2(), graphicsContext.GlesUniforms.Dithering);

        PvrGlCache cache = PvrGl.CommandCache;
        cache.UseProgram(shader.Program);
        if (shader.TrilinearAlpha != -1)
            PvrGl.Uniform1f(shader.TrilinearAlpha, trilinearAlpha);
        if (gpuPalette != 0)
        {
            int paletteIndex = polygon.Tcw.PixelFmt == (uint)PixelFormat.PixelPal4
                ? (int)(polygon.Tcw.PalSelect << 4) : (int)((polygon.Tcw.PalSelect >> 4) << 8);
            PvrGl.Uniform1i(shader.PaletteIndex, paletteIndex);
            if (gpuPalette == 2 && shader.TexSize != -1)
            {
                float* size = stackalloc float[2] { texture!.Width, texture.Height };
                PvrGl.Uniform2fv(shader.TexSize, 1, size);
            }
        }
        if (mode == TileClipping.Inside)
            PvrGl.Uniform4f(shader.ClipTest, clipRect.Origin.X, clipRect.Origin.Y, clipRect.BottomRight().X, clipRect.BottomRight().Y);
        if (graphicsContext.Module.ModifierVolumes)
        {
            uint stencil = polygon.Pcw.Shadow != 0 ? 0x80u : 0;
            cache.StencilFunc(PvrGl.Always, (int)stencil, stencil);
        }
        if (texture != null)
        {
            cache.BindTexture(PvrGl.Texture2D, texture.TextureId);
            SetTextureRepeatMode(PvrGl.TextureWrapS, polygon.Tsp.ClampU, polygon.Tsp.FlipU);
            SetTextureRepeatMode(PvrGl.TextureWrapT, polygon.Tsp.ClampV, polygon.Tsp.FlipV);
            bool nearestFilter;
            if (gpuPalette != 0)
                nearestFilter = true;
            else if (graphicsContext.Module.TextureFiltering == 0)
                nearestFilter = polygon.Tsp.FilterMode == 0;
            else if (graphicsContext.Module.TextureFiltering == 1)
                nearestFilter = true;
            else
                nearestFilter = false;
            bool mipmapped = texture.IsMipmapped();

            if (nearestFilter)
            {
                cache.TexParameteri(PvrGl.Texture2D, PvrGl.TextureMinFilter, PvrGl.Nearest);
                cache.TexParameteri(PvrGl.Texture2D, PvrGl.TextureMagFilter, PvrGl.Nearest);
            }
            else
            {
                cache.TexParameteri(PvrGl.Texture2D, PvrGl.TextureMinFilter,
                    mipmapped && listType != ListType_Punch_Through ? PvrGl.LinearMipmapNearest : PvrGl.Linear);
                cache.TexParameteri(PvrGl.Texture2D, PvrGl.TextureMagFilter, PvrGl.Linear);
            }
            if (!graphicsContext.Capabilities.IsGles && graphicsContext.Capabilities.Major >= 3 && mipmapped)
                PvrGl.TexParameterf(PvrGl.Texture2D, PvrGl.TextureLodBias, PvrTextureCache.DAdjustLodBias[polygon.Tsp.MipMapD]);
            if (graphicsContext.Capabilities.MaxAnisotropy > 1f)
            {
                if (graphicsContext.Module.AnisotropicFiltering > 1 && !nearestFilter)
                {
                    PvrGl.TexParameterf(PvrGl.Texture2D, PvrGl.TextureMaxAnisotropy,
                        Math.Min(graphicsContext.Module.AnisotropicFiltering, graphicsContext.Capabilities.MaxAnisotropy));
                    if (mipmapped && listType != ListType_Punch_Through)
                        cache.TexParameteri(PvrGl.Texture2D, PvrGl.TextureMinFilter, PvrGl.LinearMipmapLinear);
                }
                else
                    PvrGl.TexParameterf(PvrGl.Texture2D, PvrGl.TextureMaxAnisotropy, 1f);
            }
        }
        cache.Enable(PvrGl.Blend);
        cache.BlendFunc(SrcBlendGl[polygon.Tsp.SrcInstr], DstBlendGl[polygon.Tsp.DstInstr]);
        SetCull(polygon.Isp.CullMode ^ cflip ^ 1);
        if (listType == ListType_Punch_Through || (listType == ListType_Translucent && sortingEnabled))
            cache.DepthFunc(ZFunction[6]);
        else
            cache.DepthFunc(ZFunction[polygon.Isp.DepthMode]);

        if (sortingEnabled)
            cache.DepthMask(0);
        else
            cache.DepthMask(listType == ListType_Punch_Through || polygon.Isp.ZWriteDis == 0 ? (byte)1 : (byte)0);
        if (shader.Naomi2)
            PvrGlNaomi2.SetN2Uniforms(polygon, shader, context);
    }

    private static void DrawList(PvrGlGraphicsContext graphicsContext, List<PolyParam> polygons, uint first, uint count, uint listType, bool sortingEnabled)
    {
        if (count == 0)
            return;
        PvrGlCache cache = PvrGl.CommandCache;
        cache.Enable(PvrGl.StencilTest);
        cache.StencilFunc(PvrGl.Always, 0, 0);
        cache.StencilOp(PvrGl.Keep, PvrGl.Keep, PvrGl.Replace);

        for (uint i = first; count > 0; count--, i++)
        {
            PolyParam polygon = polygons[(int)i];
            if (polygon.Count < 3)
                continue;
            if ((listType == ListType_Opaque || (listType == ListType_Translucent && !sortingEnabled)) && polygon.Isp.DepthMode == 0)
                continue;
            SetGpState(graphicsContext, polygon, listType, sortingEnabled);
            PvrGl.DrawElements(PvrGl.TriangleStrip, (int)polygon.Count, graphicsContext.Capabilities.IndexType, (nint)(graphicsContext.Capabilities.GetIndexSize() * polygon.First));
            Check(graphicsContext.Module);
        }
    }

    private static void DrawSorted(PvrGlGraphicsContext graphicsContext, uint first, uint count, bool multipass)
    {
        if (count == 0)
            return;
        PvrGlCache cache = PvrGl.CommandCache;
        cache.Enable(PvrGl.StencilTest);
        cache.StencilFunc(PvrGl.Always, 0, 0);
        cache.StencilOp(PvrGl.Keep, PvrGl.Keep, PvrGl.Replace);
        RenderContext context = graphicsContext.RenderContext!;
        uint end = first + count;
        for (uint i = first; i < end; i++)
        {
            SortedTriangle triangle = context.SortedTriangles[(int)i];
            PolyParam polygon = context.GlobalParamTr[(int)triangle.PolyIndex];
            SetGpState(graphicsContext, polygon, ListType_Translucent, true);
            PvrGl.DrawElements(PvrGl.Triangles, (int)triangle.Count, graphicsContext.Capabilities.IndexType, (nint)(graphicsContext.Capabilities.GetIndexSize() * triangle.First));
        }
        if (multipass && graphicsContext.Module.TranslucentPolygonDepthMask)
        {
            PvrGl.ColorMask(0, 0, 0, 0);
            cache.Disable(PvrGl.Blend);
            cache.StencilMask(0);
            cache.UseProgram(graphicsContext.GlesModifierShader.Program);
            PvrGl.Uniform1f(graphicsContext.GlesModifierShader.ShaderColor, 1f);
            cache.DepthFunc(PvrGl.Gequal);
            cache.DepthMask(1);
            for (uint i = first; i < end; i++)
            {
                SortedTriangle triangle = context.SortedTriangles[(int)i];
                PolyParam polygon = context.GlobalParamTr[(int)triangle.PolyIndex];
                if (polygon.Isp.ZWriteDis == 0)
                {
                    SetCull(polygon.Isp.CullMode ^ 1);
                    PvrGl.DrawElements(PvrGl.Triangles, (int)triangle.Count, graphicsContext.Capabilities.IndexType, (nint)(graphicsContext.Capabilities.GetIndexSize() * triangle.First));
                }
            }
            cache.StencilMask(0xff);
            PvrGl.ColorMask(1, 1, 1, 1);
        }
    }

    internal static void SetMvsMode(PvrGlModifierVolumeMode mode, ISP_Modvol isp)
    {
        PvrGlCache cache = PvrGl.CommandCache;
        if (mode == PvrGlModifierVolumeMode.Xor)
        {
            cache.Enable(PvrGl.DepthTest);
            cache.StencilMask(2);
            cache.StencilFunc(PvrGl.Always, 0, 2);
            cache.StencilOp(PvrGl.Keep, PvrGl.Keep, PvrGl.Invert);
            SetCull(isp.CullMode);
        }
        else if (mode == PvrGlModifierVolumeMode.Or)
        {
            cache.Enable(PvrGl.DepthTest);
            cache.StencilMask(2);
            cache.StencilFunc(PvrGl.Always, 2, 2);
            cache.StencilOp(PvrGl.Keep, PvrGl.Keep, PvrGl.Replace);
            SetCull(isp.CullMode);
        }
        else
        {
            cache.Disable(PvrGl.DepthTest);
            cache.StencilMask(3);
            if (mode == PvrGlModifierVolumeMode.Inclusion)
            {
                cache.StencilFunc(PvrGl.Lequal, 1, 3);
                cache.StencilOp(PvrGl.Zero, PvrGl.Zero, PvrGl.Replace);
            }
            else
            {
                cache.StencilFunc(PvrGl.Equal, 1, 3);
                cache.StencilOp(PvrGl.Zero, PvrGl.Zero, PvrGl.Keep);
            }
        }
    }

    internal static void SetupMainVbo(PvrGlGraphicsContext graphicsContext)
    {
        graphicsContext.GlesVertexBuffers.MainVao.Bind(graphicsContext, graphicsContext.GlesVertexBuffers.Geometry!, graphicsContext.GlesVertexBuffers.Indices);
        Check(graphicsContext.Module);
    }

    private static void SetupModvolVbo(PvrGlGraphicsContext graphicsContext)
    {
        graphicsContext.GlesVertexBuffers.ModvolVao.Bind(graphicsContext, graphicsContext.GlesVertexBuffers.Modvols!);
    }

    internal static void DrawModVols(PvrGlGraphicsContext graphicsContext, uint first, uint count)
    {
        RenderContext context = graphicsContext.RenderContext!;
        if (count == 0 || context.ModTrig.Count == 0)
            return;

        SetupModvolVbo(graphicsContext);
        PvrGlCache cache = PvrGl.CommandCache;
        cache.Disable(PvrGl.Blend);
        SetBaseClipping(graphicsContext);
        cache.Enable(PvrGl.DepthTest);
        cache.DepthMask(0);
        cache.DepthFunc(PvrGl.Greater);
        PvrGl.ColorMask(0, 0, 0, 0);

        int modBase = -1;
        int currentMvMat = -1;
        int currentProjMat = -1;
        for (uint i = 0; i < count; i++)
        {
            ModifierVolumeParam param = context.GlobalParamMvo[(int)(first + i)];
            if (param.Count == 0)
                continue;
            if (param.IsNaomi2())
            {
                cache.UseProgram(graphicsContext.GlesNaomiModifierShader.Program);
                if (param.MvMatrix != currentMvMat)
                {
                    currentMvMat = param.MvMatrix;
                    fixed (float* matrix = CollectionsMarshal.AsSpan(context.Matrices)[currentMvMat].Mat)
                        PvrGl.UniformMatrix4fv(graphicsContext.GlesNaomiModifierShader.MvMat, 1, 0, matrix);
                }
                if (param.ProjMatrix != currentProjMat)
                {
                    currentProjMat = param.ProjMatrix;
                    fixed (float* matrix = CollectionsMarshal.AsSpan(context.Matrices)[currentProjMat].Mat)
                        PvrGl.UniformMatrix4fv(graphicsContext.GlesNaomiModifierShader.ProjMat, 1, 0, matrix);
                }
            }
            else
            {
                cache.UseProgram(graphicsContext.GlesModifierShader.Program);
            }
            PvrRect clipRect = default;
            SetTileClip(graphicsContext, param.TileClip, ref clipRect);
            uint mode = param.Isp.DepthMode;
            if (modBase == -1)
                modBase = (int)param.First;
            SetMvsMode(param.Isp.VolumeLast == 0 && mode > 0 ? PvrGlModifierVolumeMode.Or : PvrGlModifierVolumeMode.Xor, param.Isp);
            PvrGl.DrawArrays(PvrGl.Triangles, (int)param.First * 3, (int)param.Count * 3);
            if (mode == 1 || mode == 2)
            {
                SetMvsMode(mode == 1 ? PvrGlModifierVolumeMode.Inclusion : PvrGlModifierVolumeMode.Exclusion, param.Isp);
                PvrGl.DrawArrays(PvrGl.Triangles, modBase * 3, ((int)(param.First + param.Count) - modBase) * 3);
                modBase = -1;
            }
        }

        SetCull(0);
        PvrGl.ColorMask(1, 1, 1, 1);
        SetBaseClipping(graphicsContext);
        cache.Enable(PvrGl.Blend);
        cache.BlendFunc(PvrGl.SrcAlpha, PvrGl.OneMinusSrcAlpha);
        cache.Enable(PvrGl.StencilTest);
        cache.StencilFunc(PvrGl.Equal, 0x81, 0x81);
        cache.StencilMask(0x3);
        cache.StencilOp(PvrGl.Zero, PvrGl.Zero, PvrGl.Zero);
        cache.Disable(PvrGl.DepthTest);
        SetupMainVbo(graphicsContext);
        PvrGl.DrawArrays(PvrGl.TriangleStrip, 0, 4);
        cache.Enable(PvrGl.DepthTest);
    }

    internal static void DrawStrips(PvrGlGraphicsContext graphicsContext)
    {
        SetupMainVbo(graphicsContext);
        PvrGl.ActiveTexture(PvrGl.Texture0);
        RenderContext context = graphicsContext.RenderContext!;
        RenderPass previous = default;
        for (int passIndex = 0; passIndex < context.RenderPasses.Count; passIndex++)
        {
            RenderPass current = context.RenderPasses[passIndex];
            PvrRuntime.Log.Debug("Render pass {0} OP {1} PT {2} TR {3} MV {4}", passIndex + 1,
                current.OpCount - previous.OpCount, current.PtCount - previous.PtCount,
                current.TrCount - previous.TrCount, current.MvoCount - previous.MvoCount);
            PvrGl.CommandCache.Enable(PvrGl.DepthTest);
            PvrGl.CommandCache.DepthMask(1);
            DrawList(graphicsContext, context.GlobalParamOp, previous.OpCount, current.OpCount - previous.OpCount, ListType_Opaque, false);
            DrawList(graphicsContext, context.GlobalParamPt, previous.PtCount, current.PtCount - previous.PtCount, ListType_Punch_Through, false);
            if (graphicsContext.Module.ModifierVolumes)
                DrawModVols(graphicsContext, previous.MvoCount, current.MvoCount - previous.MvoCount);
            if (current.AutoSort)
            {
                if (!graphicsContext.Module.PerStripSorting)
                    DrawSorted(graphicsContext, previous.SortedTrCount, current.SortedTrCount - previous.SortedTrCount,
                        passIndex < context.RenderPasses.Count - 1);
                else
                    DrawList(graphicsContext, context.GlobalParamTr, previous.TrCount, current.TrCount - previous.TrCount, ListType_Translucent, true);
            }
            else
            {
                DrawList(graphicsContext, context.GlobalParamTr, previous.TrCount, current.TrCount - previous.TrCount, ListType_Translucent, false);
            }
            previous = current;
        }
    }

    internal static void WriteFramebufferToVram(PvrGlGraphicsContext graphicsContext)
    {
        RenderContext context = graphicsContext.RenderContext!;
        uint width = (uint)context.GlobClip.X;
        uint height = (uint)context.GlobClip.Y;
        PvrTransformMatrix.GetWriteFramebufferToVramParams(context, out PvrInt2 scaledSize, out PvrRect finalClip);
        PvrGlCache cache = PvrGl.CommandCache;
        if (scaledSize.X != (int)width || scaledSize.Y != (int)height)
        {
            int scaledWidth = scaledSize.X;
            int scaledHeight = scaledSize.Y;
            if (graphicsContext.FramebufferScaling.Framebuffer is { } framebuffer
                && (framebuffer.GetWidth() != scaledWidth || framebuffer.GetHeight() != scaledHeight))
            {
                framebuffer.Dispose();
                graphicsContext.FramebufferScaling.Framebuffer = null;
            }
            graphicsContext.FramebufferScaling.Framebuffer ??= new PvrGlFramebuffer(graphicsContext, scaledWidth, scaledHeight);
            if (graphicsContext.Capabilities.BogusBlitFramebuffer)
            {
                graphicsContext.FramebufferScaling.Framebuffer.Bind();
                PvrGl.Viewport(0, 0, scaledWidth, scaledHeight);
                cache.Disable(PvrGl.ScissorTest);
                cache.ClearColor(0f, 0f, 0f, 0f);
                PvrGl.Clear(PvrGl.ColorBufferBit);
                cache.BindTexture(PvrGl.Texture2D, graphicsContext.OutputFramebuffer.Framebuffer!.GetTexture());
                cache.TexParameteri(PvrGl.Texture2D, PvrGl.TextureMinFilter, PvrGl.Linear);
                cache.TexParameteri(PvrGl.Texture2D, PvrGl.TextureMagFilter, PvrGl.Linear);
                cache.Disable(PvrGl.Blend);
                graphicsContext.QuadDrawer!.Draw(graphicsContext.OutputFramebuffer.Framebuffer.GetTexture(), false);
            }
            else
            {
                graphicsContext.OutputFramebuffer.Framebuffer!.Bind(PvrGl.ReadFramebuffer);
                graphicsContext.FramebufferScaling.Framebuffer.Bind(PvrGl.DrawFramebuffer);
                cache.Disable(PvrGl.ScissorTest);
                PvrGl.BlitFramebuffer(0, 0, (int)width, (int)height, 0, 0, scaledWidth, scaledHeight, PvrGl.ColorBufferBit, PvrGl.Linear);
                graphicsContext.FramebufferScaling.Framebuffer.Bind();
            }
            width = (uint)scaledWidth;
            height = (uint)scaledHeight;
        }

        uint address = context.FbWSof1 & graphicsContext.Module.VramMask;
        PvrGl.PixelStorei(PvrGl.PackAlignment, 1);
        uint lineStride = context.FbWLineStride * 8;
        using var buffer = new PvrPixelBuffer<uint>();
        buffer.Init(width, height);
        byte* pixels = (byte*)buffer.Data();
        PvrGl.ReadPixels(0, 0, (int)width, (int)height, PvrGl.Rgba, PvrGl.UnsignedByte, pixels);
        PvrTextureCache.WriteFramebuffer(graphicsContext.Module, width, height, pixels, address, context.FbWCtrl, lineStride, finalClip);
        PvrGl.BindFramebuffer(PvrGl.Framebuffer, graphicsContext.OutputFramebuffer.OriginalFbo);
        Check(graphicsContext.Module);
    }

    private static void UpdateLightgunTexture(PvrGlGraphicsContext graphicsContext)
    {
        if (graphicsContext.LightgunTextureId == 0)
        {
            PvrGlCache cache = PvrGl.CommandCache;
            graphicsContext.LightgunTextureId = cache.GenTexture();
            cache.BindTexture(PvrGl.Texture2D, graphicsContext.LightgunTextureId);
            cache.TexParameteri(PvrGl.Texture2D, PvrGl.TextureMinFilter, PvrGl.Nearest);
            cache.TexParameteri(PvrGl.Texture2D, PvrGl.TextureMagFilter, PvrGl.Nearest);
            fixed (uint* data = PvrOsd.GetCrosshairTextureData())
                PvrGl.TexImage2D(PvrGl.Texture2D, 0, PvrGl.Rgba, 16, 16, 0, PvrGl.Rgba, PvrGl.UnsignedByte, data);
        }
    }

    private static void DrawGunCrosshair(PvrGlGraphicsContext graphicsContext, int port, int width, int height)
    {
        (float x, float y) = PvrOsd.GetCrosshairPosition(graphicsContext.Module, graphicsContext.DisplaySettings, port);
        float halfWidth = graphicsContext.Module.CrosshairSize * graphicsContext.DisplaySettings.UiScale / 2f;
        float halfHeight = halfWidth;

        UpdateLightgunTexture(graphicsContext);
        float x1 = (x + halfWidth) * 2 / width - 1;
        float y1 = -(y + halfHeight) * 2 / height + 1;
        x = (x - halfWidth) * 2 / width - 1;
        y = -(y - halfHeight) * 2 / height + 1;
        float* vertices = stackalloc float[20]
        {
            x, y1, 1f, 0f, 0f,
            x, y, 1f, 0f, 1f,
            x1, y1, 1f, 1f, 0f,
            x1, y, 1f, 1f, 1f,
        };
        uint rgba = graphicsContext.Module.CrosshairColor[port];
        float* color = stackalloc float[4]
        {
            (rgba & 0xff) / 255f,
            ((rgba >> 8) & 0xff) / 255f,
            ((rgba >> 16) & 0xff) / 255f,
            ((rgba >> 24) & 0xff) / 255f,
        };
        PvrGl.CommandCache.Enable(PvrGl.Blend);
        PvrGl.CommandCache.BlendFunc(PvrGl.SrcAlpha, PvrGl.OneMinusSrcAlpha);
        graphicsContext.QuadDrawer!.Draw(graphicsContext.LightgunTextureId, false, false, vertices, color);
    }

    internal static void DrawCrosshairs(PvrGlGraphicsContext graphicsContext, int width, int height)
    {
        width = graphicsContext.DisplaySettings.Width;
        height = graphicsContext.DisplaySettings.Height;
        PvrGl.Viewport(0, 0, width, height);
        PvrGl.BindFramebuffer(PvrGl.Framebuffer, graphicsContext.OutputFramebuffer.OriginalFbo);
        for (int i = 0; i < 4; i++)
            if (PvrOsd.CrosshairNeeded(graphicsContext.Module, i))
                DrawGunCrosshair(graphicsContext, i, width, height);
        Check(graphicsContext.Module);
    }

    internal static void TermLightgun(PvrGlGraphicsContext graphicsContext)
    {
        fixed (uint* texture = &graphicsContext.LightgunTextureId)
            PvrGl.CommandCache.DeleteTextures(1, texture);
        graphicsContext.LightgunTextureId = 0;
    }
}

internal sealed unsafe partial class PvrGlMainVertexArray
{
    protected override void DefineVtxAttribs(PvrGlGraphicsContext graphicsContext)
    {
        PvrGl.EnableVertexAttribArray(PvrGles.VertexPosArray);
        PvrGl.VertexAttribPointer(PvrGles.VertexPosArray, 3, PvrGl.Float, 0, sizeof(TaVertex), Marshal.OffsetOf<TaVertex>(nameof(TaVertex.X)));

        PvrGl.EnableVertexAttribArray(PvrGles.VertexColBaseArray);
        PvrGl.VertexAttribPointer(PvrGles.VertexColBaseArray, 4, PvrGl.UnsignedByte, 1, sizeof(TaVertex), Marshal.OffsetOf<TaVertex>(nameof(TaVertex.Col)));

        PvrGl.EnableVertexAttribArray(PvrGles.VertexColOffsArray);
        PvrGl.VertexAttribPointer(PvrGles.VertexColOffsArray, 4, PvrGl.UnsignedByte, 1, sizeof(TaVertex), Marshal.OffsetOf<TaVertex>(nameof(TaVertex.Spc)));

        PvrGl.EnableVertexAttribArray(PvrGles.VertexUvArray);
        PvrGl.VertexAttribPointer(PvrGles.VertexUvArray, 2, PvrGl.Float, 0, sizeof(TaVertex), Marshal.OffsetOf<TaVertex>(nameof(TaVertex.U)));

        PvrGl.EnableVertexAttribArray(PvrGles.VertexNormArray);
        PvrGl.VertexAttribPointer(PvrGles.VertexNormArray, 3, PvrGl.Float, 0, sizeof(TaVertex), Marshal.OffsetOf<TaVertex>(nameof(TaVertex.Nx)));
    }
}

internal sealed unsafe partial class PvrGlModvolVertexArray
{
    protected override void DefineVtxAttribs(PvrGlGraphicsContext graphicsContext)
    {
        PvrGl.EnableVertexAttribArray(PvrGles.VertexPosArray);
        PvrGl.VertexAttribPointer(PvrGles.VertexPosArray, 3, PvrGl.Float, 0, sizeof(float) * 3, 0);
        PvrGl.DisableVertexAttribArray(PvrGles.VertexUvArray);
        PvrGl.DisableVertexAttribArray(PvrGles.VertexColOffsArray);
        PvrGl.DisableVertexAttribArray(PvrGles.VertexColBaseArray);
    }
}

internal unsafe partial class PvrOpenGlRenderer
{
    private static readonly float[] ShiftedVertices =
    [
        -1f, -1f, 1f, 0f, 1f,
        -1f,  1f, 1f, 0f, 0f,
         1f, -1f, 1f, 1f, 1f,
         1f,  1f, 1f, 1f, 0f,
    ];

    private static readonly float[] RotatedVertices =
    [
        -1f,  1f, 1f, 1f, 0f,
        -1f, -1f, 1f, 1f, 1f,
         1f,  1f, 1f, 0f, 0f,
         1f, -1f, 1f, 0f, 1f,
    ];

    internal override void RenderFramebuffer(in PvrFramebufferInfo info)
    {
        PvrGlContext gl = HostContext.Capabilities;
        HostContext.RenderContext = null;
        PvrGles.GlReadFramebuffer(HostContext, info);
        SaveCurrentFramebuffer();
        try
        {
            InitVideoRoutingFramebuffer();
            PvrTransformMatrix.GetVideoShift(HostContext.Module, out HostContext.OutputFramebuffer.ShiftX, out HostContext.OutputFramebuffer.ShiftY);
            if (HostContext.SecondOutputFramebuffer.Framebuffer is { } framebuffer
                && (HostContext.DreamcastFramebuffer.Width != framebuffer.GetWidth() || HostContext.DreamcastFramebuffer.Height != framebuffer.GetHeight()))
            {
                framebuffer.Dispose();
                HostContext.SecondOutputFramebuffer.Framebuffer = null;
            }
            if (HostContext.SecondOutputFramebuffer.Framebuffer == null)
                HostContext.SecondOutputFramebuffer.Framebuffer = new PvrGlFramebuffer(HostContext, HostContext.DreamcastFramebuffer.Width, HostContext.DreamcastFramebuffer.Height, false, true);
            else
                HostContext.SecondOutputFramebuffer.Framebuffer.Bind();
            PvrGles.Check(HostContext.Module);
            HostContext.SecondOutputFramebuffer.Ready = true;
            Width = HostContext.DreamcastFramebuffer.Width;
            Height = HostContext.DreamcastFramebuffer.Height;
            HostContext.OutputFramebuffer.AspectRatio = PvrTransformMatrix.GetDcFramebufferAspectRatio(HostContext.Module);

            PvrGl.Viewport(0, 0, HostContext.DreamcastFramebuffer.Width, HostContext.DreamcastFramebuffer.Height);
            PvrGlCache cache = PvrGl.CommandCache;
            cache.Disable(PvrGl.ScissorTest);
            if (info.ReadControl.fb_enable == 0 || info.VideoControl.blank_video == 1)
            {
                cache.ClearColor(info.VideoBorderColor.Red(), info.VideoBorderColor.Green(), info.VideoBorderColor.Blue(), 1f);
                PvrGl.Clear(PvrGl.ColorBufferBit);
            }
            else
            {
                cache.Disable(PvrGl.Blend);
                HostContext.QuadDrawer!.Draw(HostContext.DreamcastFramebuffer.Texture, false, false);
            }
            RenderLastFrameCore();
            DrawOsd();
            FrameRendered = true;
            ClearLastFrame = false;
            RenderVideoRouting();
        }
        finally
        {
            RestoreCurrentFramebuffer();
        }
    }

    protected bool RenderLastFrameCore()
    {
        PvrGlContext gl = HostContext.Capabilities;
        PvrGlFramebuffer? framebuffer = HostContext.SecondOutputFramebuffer.Ready ? HostContext.SecondOutputFramebuffer.Framebuffer : HostContext.OutputFramebuffer.Framebuffer;
        if (framebuffer == null)
            return false;

        int dx = 0;
        int dy = 0;
        PvrGlCache cache = PvrGl.CommandCache;
        cache.Disable(PvrGl.ScissorTest);
        int width = HostContext.DisplaySettings.Width;
        int height = HostContext.DisplaySettings.Height;
        PvrTransformMatrix.GetWindowboxDimensions(HostContext.Module, width, height, HostContext.OutputFramebuffer.AspectRatio, ref dx, ref dy, HostContext.Module.Rotate90);
        if (gl.BogusBlitFramebuffer || HostContext.Module.Rotate90)
        {
            PvrGl.Viewport(dx, dy, width - dx * 2, height - dy * 2);
            PvrGl.BindFramebuffer(PvrGl.Framebuffer, HostContext.OutputFramebuffer.OriginalFbo);
            cache.ClearColor(HostContext.Module.Registers.VO_BORDER_COL.Red(), HostContext.Module.Registers.VO_BORDER_COL.Green(), HostContext.Module.Registers.VO_BORDER_COL.Blue(), 1f);
            PvrGl.Clear(PvrGl.ColorBufferBit);
            cache.TexParameteri(PvrGl.Texture2D, PvrGl.TextureMinFilter, HostContext.Module.LinearInterpolation ? PvrGl.Linear : PvrGl.Nearest);
            cache.TexParameteri(PvrGl.Texture2D, PvrGl.TextureMagFilter, HostContext.Module.LinearInterpolation ? PvrGl.Linear : PvrGl.Nearest);
            float[]? vertices = null;
            if (HostContext.OutputFramebuffer.ShiftX != 0 || HostContext.OutputFramebuffer.ShiftY != 0)
            {
                ShiftedVertices[0] = ShiftedVertices[5] = -1f + HostContext.OutputFramebuffer.ShiftX * 2f / framebuffer.GetWidth();
                ShiftedVertices[10] = ShiftedVertices[15] = ShiftedVertices[0] + 2;
                ShiftedVertices[1] = ShiftedVertices[11] = -1f - HostContext.OutputFramebuffer.ShiftY * 2f / framebuffer.GetHeight();
                ShiftedVertices[6] = ShiftedVertices[16] = ShiftedVertices[1] + 2;
                vertices = ShiftedVertices;
            }
            cache.Disable(PvrGl.Blend);
            fixed (float* pixels = vertices)
                HostContext.QuadDrawer!.Draw(framebuffer.GetTexture(), HostContext.Module.Rotate90, true, pixels);
        }
        else
        {
            framebuffer.Bind(PvrGl.ReadFramebuffer);
            PvrGl.BindFramebuffer(PvrGl.DrawFramebuffer, HostContext.OutputFramebuffer.OriginalFbo);
            cache.ClearColor(HostContext.Module.Registers.VO_BORDER_COL.Red(), HostContext.Module.Registers.VO_BORDER_COL.Green(), HostContext.Module.Registers.VO_BORDER_COL.Blue(), 1f);
            PvrGl.Clear(PvrGl.ColorBufferBit);
            PvrGl.BlitFramebuffer((int)-HostContext.OutputFramebuffer.ShiftX, (int)-HostContext.OutputFramebuffer.ShiftY,
                (int)(framebuffer.GetWidth() - HostContext.OutputFramebuffer.ShiftX), (int)(framebuffer.GetHeight() - HostContext.OutputFramebuffer.ShiftY),
                dx, height - dy, width - dx, dy, PvrGl.ColorBufferBit,
                (uint)(HostContext.Module.LinearInterpolation ? PvrGl.Linear : PvrGl.Nearest));
            PvrGl.BindFramebuffer(PvrGl.Framebuffer, HostContext.OutputFramebuffer.OriginalFbo);
        }
        return true;
    }

    private PvrGlFramebuffer? _captureFramebuffer;
    private uint _capturePixelFormat;
    private sealed class SharedCaptureSlot(int index)
    {
        internal readonly object ReturnGate = new();
        internal readonly int Index = index;
        internal PvrGlFramebuffer? Framebuffer;
        internal nint ReturnedFence;
        internal long Generation;
        internal int AcceptingReturn;
        internal Func<nint, bool>? ReturnFence;

        internal void BeginGeneration()
        {
            lock (ReturnGate)
            {
                long generation = Generation = Interlocked.Increment(ref _sharedCaptureGeneration);
                ReturnFence = fence =>
                {
                    lock (ReturnGate)
                    {
                        if (fence == 0 || AcceptingReturn == 0 || Generation != generation || ReturnedFence != 0)
                            return false;
                        ReturnedFence = fence;
                        return true;
                    }
                };
            }
        }

        internal void SetAcceptingReturn(bool accepting)
        {
            lock (ReturnGate) AcceptingReturn = accepting ? 1 : 0;
        }
    }
    private readonly SharedCaptureSlot[] _sharedCaptures = [new(0), new(1)];
    private static long _sharedCaptureGeneration;
    private int _nextSharedCapture;

    private static void WaitReturnedCapture(SharedCaptureSlot slot)
    {
        nint fence;
        lock (slot.ReturnGate)
        {
            fence = slot.ReturnedFence;
            slot.ReturnedFence = 0;
        }
        if (fence == 0) return;
        try { PvrGl.WaitCaptureFence(fence); }
        finally { PvrGl.DeleteCaptureFence(fence); }
    }

    private void ReleaseSharedCaptures()
    {
        bool allocated = _sharedCaptures[0].Framebuffer is not null || _sharedCaptures[1].Framebuffer is not null;
        static void DisposeSlot(SharedCaptureSlot slot)
        {
            slot.SetAcceptingReturn(false);
            var framebuffer = slot.Framebuffer;
            slot.Framebuffer = null;
            slot.Generation = 0;
            slot.ReturnFence = null;
            framebuffer?.Dispose();
        }
        try
        {
            _sharedCaptures[0].SetAcceptingReturn(false);
            _sharedCaptures[1].SetAcceptingReturn(false);
            try { WaitReturnedCapture(_sharedCaptures[0]); }
            finally { WaitReturnedCapture(_sharedCaptures[1]); }
        }
        finally
        {
            try { if (allocated) PvrGl.FinishCapture(); }
            finally
            {
                try { DisposeSlot(_sharedCaptures[0]); }
                finally { DisposeSlot(_sharedCaptures[1]); }
            }
        }
    }
    private sealed class PackReadbackSlot
    {
        internal uint Buffer;
        internal int Capacity, Width, Height;
        internal uint Format;
        internal nint Fence;
        internal long Sequence;
        internal TimeSpan Timestamp;
    }
    private readonly PackReadbackSlot[] _packReadbacks = [new(), new()];
    private int _packReadbackHead, _packReadbackCount;
    private bool? _supportsPackReadback;
    internal bool SupportsQueuedReadback => _supportsPackReadback ??= PvrGl.SupportsPackReadback(HostContext);
    internal bool IsFrameReadbackQueueFull => _packReadbackCount == _packReadbacks.Length;
    internal int PendingFrameReadbacks => _packReadbackCount;

    internal bool EnqueueFrameReadback(long sequence, TimeSpan timestamp)
    {
        if (!SupportsQueuedReadback)
            return false;
        if (IsFrameReadbackQueueFull)
            return false;
        var slot = _packReadbacks[(_packReadbackHead + _packReadbackCount) % _packReadbacks.Length];
        slot.Sequence = sequence;
        slot.Timestamp = timestamp;
        int width = 0, height = 0;
        bool queued = false;
        try
        {
            queued = ReadLastFrame(null, ref width, ref height, null, true, null, out _, slot);
            if (queued) _packReadbackCount++;
        }
        finally
        {
            if (!queued) ClearPackFence(slot);
        }
        return queued;
    }

    internal byte[]? ReadQueuedVideoFrame(out int width, out int height, out long sequence,
        out TimeSpan timestamp, Func<int, byte[]>? getDestination, bool wait = false)
    {
        width = height = 0;
        sequence = 0;
        timestamp = default;
        if (_packReadbackCount == 0)
            return null;
        var slot = _packReadbacks[_packReadbackHead];
        uint status = PvrGl.PollCaptureFence(slot.Fence);
        const uint timeoutExpired = 0x911b, alreadySignaled = 0x911a, conditionSatisfied = 0x911c;
        if (status == timeoutExpired && !wait)
            return null;
        if (status is not (timeoutExpired or alreadySignaled or conditionSatisfied))
            throw new PvrRendererException("OpenGL frame readback fence failed.");
        int length = checked(slot.Width * slot.Height * sizeof(uint));
        byte[] destination = getDestination?.Invoke(length) ?? GC.AllocateUninitializedArray<byte>(length);
        ArgumentOutOfRangeException.ThrowIfLessThan(destination.Length, length);
        int previous = 0;
        PvrGl.GetIntegerv(PvrGl.PixelPackBufferBinding, &previous);
        try
        {
            PvrGl.BindBuffer(PvrGl.PixelPackBuffer, slot.Buffer);
            // GL_MAP_READ_BIT synchronizes this oldest PBO when saturation requires
            // backpressure. Normal polling never reaches this call before readiness.
            void* mapped = PvrGl.MapPackReadback(length);
            if (mapped == null)
                throw new PvrRendererException("OpenGL frame readback mapping failed.");
            try
            {
                new ReadOnlySpan<byte>(mapped, length).CopyTo(destination);
            }
            finally
            {
                if (!PvrGl.UnmapPackReadback())
                    throw new PvrRendererException("OpenGL frame readback buffer became invalid.");
            }
        }
        finally
        {
            PvrGl.BindBuffer(PvrGl.PixelPackBuffer, (uint)previous);
        }
        ConvertCapturePixels(destination, length, slot.Format);
        width = slot.Width;
        height = slot.Height;
        sequence = slot.Sequence;
        timestamp = slot.Timestamp;
        nint fence = slot.Fence;
        slot.Fence = 0;
        PvrGl.DeleteCaptureFence(fence);
        _packReadbackHead = (_packReadbackHead + 1) % _packReadbacks.Length;
        _packReadbackCount--;
        return destination;
    }

    internal void InvalidateFrameReadbacks()
    {
        try { ClearPackFences(_packReadbacks, 0); }
        finally
        {
            _packReadbackHead = _packReadbackCount = 0;
        }
    }

    private static void ClearPackFences(PackReadbackSlot[] slots, int index)
    {
        try { ClearPackFence(slots[index]); }
        finally
        {
            if (index + 1 < slots.Length) ClearPackFences(slots, index + 1);
        }
    }

    private static void ClearPackFence(PackReadbackSlot slot)
    {
        nint fence = slot.Fence;
        slot.Fence = 0;
        if (fence != 0) PvrGl.DeleteCaptureFence(fence);
    }

    protected void ReleaseCaptureReadbacks()
    {
        static void Release(PackReadbackSlot[] slots, int index)
        {
            var slot = slots[index];
            try
            {
                try { ClearPackFence(slot); }
                finally
                {
                    uint buffer = slot.Buffer;
                    slot.Buffer = 0;
                    slot.Capacity = 0;
                    if (buffer != 0) PvrGl.DeleteBuffers(1, &buffer);
                }
            }
            finally
            {
                if (index + 1 < slots.Length) Release(slots, index + 1);
            }
        }
        try { Release(_packReadbacks, 0); }
        finally
        {
            _packReadbackHead = _packReadbackCount = 0;
            _supportsPackReadback = null;
            var framebuffer = _captureFramebuffer;
            _captureFramebuffer = null;
            try { framebuffer?.Dispose(); }
            finally { ReleaseSharedCaptures(); }
        }
    }

    private static void ConvertCapturePixels(byte[] destination, int length, uint format)
    {
        for (int i = 0; i < length; i += sizeof(uint))
        {
            if (format == PvrGl.Rgba)
                (destination[i], destination[i + 2]) = (destination[i + 2], destination[i]);
            destination[i + 3] = 255;
        }
    }

    internal byte[]? ReadVideoFrame(out int width, out int height, Func<int, byte[]>? getDestination)
    {
        width = height = 0;
        return ReadLastFrame(null, ref width, ref height, null, true, getDestination, out byte[]? result)
            ? result : null;
    }

    internal override bool GetLastFrame(List<byte> data, ref int width, ref int height) =>
        ReadLastFrame(data, ref width, ref height, null);

    internal bool TryPresentSharedFrame(Func<uint, nint, int, int, bool> present)
    {
        if (HostContext.Capabilities.IsGles || !PvrGl.SupportsCaptureFence())
            return false;

        int width = 0;
        int height = 0;
        return ReadLastFrame(null, ref width, ref height, present);
    }

    internal bool TryPresentSharedFrame(Func<PvrOpenGlFrameOffer, bool> present)
    {
        if (HostContext.Capabilities.IsGles || !PvrGl.SupportsCaptureFence()) return false;
        if (!PvrGl.SupportsSharedCaptureReturn())
            return TryPresentSharedFrame((texture, fence, width, height) =>
                present(new(texture, fence, width, height, 0, 0, null)));
        var slot = _sharedCaptures[_nextSharedCapture];
        _nextSharedCapture = (_nextSharedCapture + 1) % _sharedCaptures.Length;
        int captureWidth = 0, captureHeight = 0;
        return ReadLastFrame(null, ref captureWidth, ref captureHeight, null, false, null, out _,
            shared: slot, presentShared: present);
    }

    private bool ReadLastFrame(List<byte>? data, ref int width, ref int height,
        Func<uint, nint, int, int, bool>? present) =>
        ReadLastFrame(data, ref width, ref height, present, false, null, out _);

    private bool ReadLastFrame(List<byte>? data, ref int width, ref int height,
        Func<uint, nint, int, int, bool>? present, bool directXrgb, Func<int, byte[]>? getXrgbDestination,
        out byte[]? xrgb, PackReadbackSlot? queued = null, SharedCaptureSlot? shared = null,
        Func<PvrOpenGlFrameOffer, bool>? presentShared = null)
    {
        xrgb = null;
        PvrGlContext gl = HostContext.Capabilities;
        PvrGlFramebuffer? framebuffer = HostContext.SecondOutputFramebuffer.Ready ? HostContext.SecondOutputFramebuffer.Framebuffer : HostContext.OutputFramebuffer.Framebuffer;
        if (framebuffer == null)
            return false;
        if (width != 0)
        {
            height = (int)(width / HostContext.OutputFramebuffer.AspectRatio);
        }
        else if (height != 0)
        {
            width = (int)(HostContext.OutputFramebuffer.AspectRatio * height);
        }
        else
        {
            width = framebuffer.GetWidth();
            height = framebuffer.GetHeight();
            if (HostContext.Module.Rotate90)
                (width, height) = (height, width);
            int adjustedWidth = (int)(HostContext.OutputFramebuffer.AspectRatio * height);
            if (width > adjustedWidth)
                height = (int)(width / HostContext.OutputFramebuffer.AspectRatio);
            else
                width = adjustedWidth;
        }

        int previousPack = 0, previousPbo = 0, previousRead = 0, previousDraw = 0;
        int* previousViewport = stackalloc int[4];
        bool separateFramebuffer = gl.Major >= 3;
        PvrGl.GetIntegerv(PvrGl.PackAlignment, &previousPack);
        PvrGl.GetIntegerv(PvrGl.FramebufferBinding, &previousDraw);
        PvrGl.GetIntegerv(PvrGl.ViewportState, previousViewport);
        if (separateFramebuffer)
        {
            PvrGl.GetIntegerv(PvrGl.ReadFramebufferBinding, &previousRead);
            PvrGl.GetIntegerv(PvrGl.PixelPackBufferBinding, &previousPbo);
        }
        try
        {
            PvrGlFramebuffer? capture;
            if (shared is not null)
            {
                WaitReturnedCapture(shared);
                capture = shared.Framebuffer;
                if (capture is null || capture.GetWidth() != width || capture.GetHeight() != height)
                {
                    if (capture is not null) PvrGl.FinishCapture();
                    shared.Framebuffer = null;
                    capture?.Dispose();
                    capture = shared.Framebuffer = new PvrGlFramebuffer(HostContext, width, height, false, true);
                    shared.BeginGeneration();
                }
            }
            else
            {
                if (_captureFramebuffer is null || _captureFramebuffer.GetWidth() != width || _captureFramebuffer.GetHeight() != height
                    || (present is not null && _captureFramebuffer.GetTexture() == 0))
                {
                    var previous = _captureFramebuffer;
                    _captureFramebuffer = null;
                    previous?.Dispose();
                    _captureFramebuffer = new PvrGlFramebuffer(HostContext, width, height, false, present is not null);
                    _capturePixelFormat = (uint)(gl.IsGles ? PvrGl.Rgba : PvrGl.Bgra);
                }
                capture = _captureFramebuffer;
            }
            capture.Bind();
            PvrGl.Viewport(0, 0, width, height);
            PvrGl.CommandCache.Disable(PvrGl.Blend);
            if (framebuffer.GetTexture() == 0)
            {
                PvrRuntime.Log.Warn("GetLastFrame: framebuffer->texture is 0");
                return false;
            }
            float[]? vertices = HostContext.Module.Rotate90 ? RotatedVertices : null;
            fixed (float* coords = vertices)
                HostContext.QuadDrawer!.Draw(framebuffer.GetTexture(), HostContext.Module.Rotate90, false, coords);

            if (present is not null || presentShared is not null)
            {
                nint fence = PvrGl.CreateCaptureFence();
                if (fence == 0)
                    return false;
                try
                {
                    PvrGl.FlushCapture();
                    if (presentShared is not null)
                    {
                        shared!.SetAcceptingReturn(true);
                        try
                        {
                            return presentShared(new(capture.GetTexture(), fence, width, height,
                                shared.Index, shared.Generation, shared.ReturnFence));
                        }
                        finally { shared.SetAcceptingReturn(false); }
                    }
                    return present!(capture.GetTexture(), fence, width, height);
                }
                finally
                {
                    PvrGl.DeleteCaptureFence(fence);
                }
            }

            PvrGl.PixelStorei(PvrGl.PackAlignment, 1);
            if (separateFramebuffer)
                PvrGl.BindBuffer(PvrGl.PixelPackBuffer, 0);
            if (directXrgb)
            {
                int length = checked(width * height * sizeof(uint));
                if (queued is not null)
                {
                    if (queued.Buffer == 0)
                    {
                        uint buffer = 0;
                        PvrGl.GenBuffers(1, &buffer);
                        queued.Buffer = buffer;
                    }
                    PvrGl.BindBuffer(PvrGl.PixelPackBuffer, queued.Buffer);
                    if (queued.Capacity != length)
                    {
                        PvrGl.BufferData(PvrGl.PixelPackBuffer, length, null, PvrGl.DynamicCopy);
                        queued.Capacity = length;
                    }
                    PvrGl.ReadPixels(0, 0, width, height, _capturePixelFormat, PvrGl.UnsignedByte, null);
                    queued.Width = width;
                    queued.Height = height;
                    queued.Format = _capturePixelFormat;
                    queued.Fence = PvrGl.CreateCaptureFence();
                    if (queued.Fence == 0)
                        throw new PvrRendererException("OpenGL frame readback fence creation failed.");
                    PvrGl.FlushCapture();
                    return true;
                }
                byte[] destination = getXrgbDestination?.Invoke(length) ?? GC.AllocateUninitializedArray<byte>(length);
                ArgumentOutOfRangeException.ThrowIfLessThan(destination.Length, length);
                fixed (byte* pixels = destination)
                    PvrGl.ReadPixels(0, 0, width, height, _capturePixelFormat, PvrGl.UnsignedByte, pixels);
                ConvertCapturePixels(destination, length, _capturePixelFormat);
                xrgb = destination;
                return true;
            }
            CollectionsMarshal.SetCount(data!, width * height * 3);
            fixed (byte* output = CollectionsMarshal.AsSpan(data))
            {
                if (gl.IsGles)
                {
                    byte[] temporary = new byte[width * height * 4];
                    fixed (byte* pixels = temporary)
                    {
                        PvrGl.ReadPixels(0, 0, width, height, PvrGl.Rgba, PvrGl.UnsignedByte, pixels);
                        byte* dst = output;
                        byte* src = pixels;
                        while (src <= pixels + temporary.Length - 1)
                        {
                            *dst++ = *src++;
                            *dst++ = *src++;
                            *dst++ = *src++;
                            src++;
                        }
                    }
                }
                else
                {
                    PvrGl.ReadPixels(0, 0, width, height, PvrGl.Rgb, PvrGl.UnsignedByte, output);
                }
            }
        }
        finally
        {
            try
            {
                PvrGl.PixelStorei(PvrGl.PackAlignment, previousPack);
                if (separateFramebuffer)
                    PvrGl.BindBuffer(PvrGl.PixelPackBuffer, (uint)previousPbo);
            }
            finally
            {
                try
                {
                    if (separateFramebuffer)
                    {
                        PvrGl.BindFramebuffer(PvrGl.ReadFramebuffer, (uint)previousRead);
                        PvrGl.BindFramebuffer(PvrGl.DrawFramebuffer, (uint)previousDraw);
                    }
                    else
                        PvrGl.BindFramebuffer(PvrGl.Framebuffer, (uint)previousDraw);
                }
                finally
                {
                    PvrGl.Viewport(previousViewport[0], previousViewport[1], previousViewport[2], previousViewport[3]);
                }
            }
        }
        PvrGles.Check(HostContext.Module);
        return true;
    }
}
