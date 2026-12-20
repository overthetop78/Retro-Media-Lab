using static RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PvrGl4;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal sealed unsafe class PvrGl4ABuffer
{
    private readonly PvrGraphicsModule _module;
    internal PvrGl4ABuffer(PvrGraphicsModule module) => _module = module;

    private bool _initializationStarted;
    private uint _pixelsBuffer;
    private uint _pixelsPointers;
    private uint _atomicBuffer;
    private readonly PvrGl4PipelineShader[] ABufferFinalShaders = [new(), new()];
    private readonly PvrGl4PipelineShader ABufferClearShader = new();
    private readonly PvrGl4PipelineShader[] ABufferTrModvolShaders = [new(), new(), new(), new()];
    private int _maxLayers;
    private long _pixelBufferSize;
    private long _allocatedPixelBufferSize;
    private sealed class OverflowReadback
    {
        internal uint Buffer;
        internal nint Fence;
        internal long Capacity;
    }
    private readonly OverflowReadback[] OverflowReadbacks = [new(), new()];
    private bool _overflowReadbackReady;
    private bool _overflowReadbackAvailable;
    private bool _overflowReadbackBusyReported;
    private int _nextOverflowReadback;
    private PvrGlBuffer? _quadBuffer;
    private PvrGlBuffer? _quadIndexBuffer;

    private sealed class AQuadVertexArray : PvrGlVertexArray
    {
        protected override void DefineVtxAttribs(PvrGlGraphicsContext graphicsContext)
        {
            PvrGl.EnableVertexAttribArray(0);
            PvrGl.VertexAttribPointer(0, 3, PvrGl.Float, 0, sizeof(float) * 3, 0);
        }
    }

    private readonly AQuadVertexArray QuadVertexArray = new();

    private const string FinalShaderSource = """

layout(binding = 0) uniform sampler2D tex;
uniform float shade_scale_factor;
#if DITHERING == 1
uniform vec4 ditherDivisor;
#endif

out vec4 FragColor;

uint pixel_list[MAX_PIXELS_PER_FRAGMENT];


int fillAndSortFragmentArray(ivec2 coords)
{
	uint idx = imageLoad(abufferPointerImg, coords).x;
	if (idx == EOL)
		return 0;
	int count = 1;
	pixel_list[0] = idx;
	idx = pixels[idx].next;
	for (; idx != EOL && count < MAX_PIXELS_PER_FRAGMENT; count++)
	{
		Pixel p = pixels[idx];
		int j = count - 1;
		Pixel jp = pixels[pixel_list[j]];
		while (j >= 0
			   && (jp.depth > p.depth
				   || (jp.depth == p.depth && getPolyIndex(jp) > getPolyIndex(p))))
		{
			pixel_list[j + 1] = pixel_list[j];
			j--;
			if (j >= 0)
				jp = pixels[pixel_list[j]];
		}
		pixel_list[j + 1] = idx;
		idx = p.next;
	}

	return count;
}

// Blend fragments back-to-front
vec4 resolveAlphaBlend(ivec2 coords) {
	
	// Copy and sort fragments into a local array
	int num_frag = fillAndSortFragmentArray(coords);
	
	vec4 finalColor = texture(tex, gl_FragCoord.xy / vec2(textureSize(tex, 0)));
	vec4 secondaryBuffer = vec4(0.0); // Secondary accumulation buffer
	
	for (int i = 0; i < num_frag; i++)
	{
		Pixel pixel = pixels[pixel_list[i]];
		PolyParam pp = tr_poly_params[getPolyNumber(pixel)];
		bool area1 = false;
		bool shadowed = false;
		if (isShadowed(pixel))
		{
			if (isTwoVolumes(pp))
				area1 = true;
			else
				shadowed = true;
		}
		vec4 srcColor;
		if (getSrcSelect(pp, area1))
			srcColor = secondaryBuffer;
		else
		{
			srcColor = unpackColors(pixel.color);
			if (shadowed)
				srcColor.rgb *= shade_scale_factor;
		}
		vec4 dstColor = getDstSelect(pp, area1) ? secondaryBuffer : finalColor;
		vec4 srcCoef;
		vec4 dstCoef;
		
		int srcBlend = getSrcBlendFunc(pp, area1);
		switch (srcBlend)
		{
			case ZERO:
				srcCoef = vec4(0.0);
				break;
			case ONE:
				srcCoef = vec4(1.0);
				break;
			case OTHER_COLOR:
				srcCoef = dstColor;
				break;
			case INVERSE_OTHER_COLOR:
				srcCoef = vec4(1.0) - dstColor;
				break;
			case SRC_ALPHA:
				srcCoef = vec4(srcColor.a);
				break;
			case INVERSE_SRC_ALPHA:
				srcCoef = vec4(1.0 - srcColor.a);
				break;
			case DST_ALPHA:
				srcCoef = vec4(dstColor.a);
				break;
			case INVERSE_DST_ALPHA:
				srcCoef = vec4(1.0 - dstColor.a);
				break;
		}
		int dstBlend = getDstBlendFunc(pp, area1);
		switch (dstBlend)
		{
			case ZERO:
				dstCoef = vec4(0.0);
				break;
			case ONE:
				dstCoef = vec4(1.0);
				break;
			case OTHER_COLOR:
				dstCoef = srcColor;
				break;
			case INVERSE_OTHER_COLOR:
				dstCoef = vec4(1.0) - srcColor;
				break;
			case SRC_ALPHA:
				dstCoef = vec4(srcColor.a);
				break;
			case INVERSE_SRC_ALPHA:
				dstCoef = vec4(1.0 - srcColor.a);
				break;
			case DST_ALPHA:
				dstCoef = vec4(dstColor.a);
				break;
			case INVERSE_DST_ALPHA:
				dstCoef = vec4(1.0 - dstColor.a);
				break;
		}
		vec4 result = clamp(dstColor * dstCoef + srcColor * srcCoef, 0.0, 1.0);
		if (getDstSelect(pp, area1))
			secondaryBuffer = result;
		else
			finalColor = result;
	}
#if DITHERING == 1
	float ditherTable[16] = float[](
		5., 13.,  7., 15.,
		9.,  1., 11.,  3.,
		6., 14.,  4., 12.,
		10., 2.,  8.,  0.
	);
	float r = ditherTable[int(mod(gl_FragCoord.y, 4.)) * 4 + int(mod(gl_FragCoord.x, 4.))];
	vec4 dv = vec4(r, r, r, 1.) / ditherDivisor;
	finalColor = clamp(floor(finalColor * 255. + dv) / 255., 0., 1.);
#endif
	
	return finalColor;
	
}

void main(void)
{
	ivec2 coords = ivec2(gl_FragCoord.xy);
	// Compute and output final color for the frame buffer
	// Visualize the number of layers in use
	//FragColor = vec4(float(fillAndSortFragmentArray(coords)) / float(MAX_PIXELS_PER_FRAGMENT * 4), 0, 0, 1);
	FragColor = resolveAlphaBlend(coords);

	// Reset pointers
	imageStore(abufferPointerImg, coords, uvec4(EOL));
}

""";

    private const string ClearShaderSource = """

void main(void)
{
	ivec2 coords = ivec2(gl_FragCoord.xy);

	// Reset pointers
	imageStore(abufferPointerImg, coords, uvec4(EOL));

	// Discard fragment so nothing is written to the framebuffer
	discard;
}

""";

    private const string TrModvolShaderSource = """

in vec3 vtx_uv;

// Must match ModifierVolumeMode enum values
#define MV_XOR		 0
#define MV_OR		 1
#define MV_INCLUSION 2
#define MV_EXCLUSION 3

void main(void)
{
#if MV_MODE == MV_XOR || MV_MODE == MV_OR
	setFragDepth(vtx_uv.z);
#endif
	ivec2 coords = ivec2(gl_FragCoord.xy);
	
	uint idx = imageLoad(abufferPointerImg, coords).x;
	int list_len = 0;
	while (idx != EOL && list_len < MAX_PIXELS_PER_FRAGMENT)
	{
		Pixel pixel = pixels[idx];
		PolyParam pp = tr_poly_params[getPolyNumber(pixel)];
		if (getShadowEnable(pp))
		{
#if MV_MODE == MV_XOR
			if (gl_FragDepth >= pixel.depth)
				atomicXor(pixels[idx].seq_num, SHADOW_STENCIL);
#elif MV_MODE == MV_OR
			if (gl_FragDepth >= pixel.depth)
				atomicOr(pixels[idx].seq_num, SHADOW_STENCIL);
#elif MV_MODE == MV_INCLUSION
			uint prev_val = atomicAnd(pixels[idx].seq_num, ~(SHADOW_STENCIL));
			if ((prev_val & (SHADOW_STENCIL|SHADOW_ACC)) == SHADOW_STENCIL)
				pixels[idx].seq_num = bitfieldInsert(pixel.seq_num, 1u, 31, 1);
#elif MV_MODE == MV_EXCLUSION
			uint prev_val = atomicAnd(pixels[idx].seq_num, ~(SHADOW_STENCIL|SHADOW_ACC));
			if ((prev_val & (SHADOW_STENCIL|SHADOW_ACC)) == SHADOW_ACC)
				pixels[idx].seq_num = bitfieldInsert(pixel.seq_num, 1u, 31, 1);
#endif
		}
		idx = pixel.next;
		list_len++;
	}
	
	discard;
}

""";

    private const string VertexShaderSource = """

in vec3 in_pos;

void main()
{
	gl_Position = vec4(in_pos, 1.0);
}

""";

    private void CompileFinalAndModVolShaders(PvrGlGraphicsContext graphicsContext)
    {
        int layers = Math.Clamp(graphicsContext.Module.PerPixelLayers, 1, 256);
        if (_maxLayers != layers)
        {
            _maxLayers = layers;
            foreach (PvrGl4PipelineShader shader in ABufferFinalShaders)
            {
                PvrGl.CommandCache.DeleteProgram(shader.Program);
                shader.Program = 0;
            }
            foreach (PvrGl4PipelineShader shader in ABufferTrModvolShaders)
            {
                PvrGl.CommandCache.DeleteProgram(shader.Program);
                shader.Program = 0;
            }
        }
        if (ABufferFinalShaders[0].Program == 0)
        {
            var vertexShader = new PvrOpenGl4Source(graphicsContext);
            vertexShader.AddSource(VertexShaderSource);
            for (int i = 0; i < ABufferFinalShaders.Length; i++)
            {
                var finalShader = new PvrOpenGl4Source(graphicsContext);
                finalShader.AddConstant("MAX_PIXELS_PER_FRAGMENT", _maxLayers)
                    .AddConstant("DITHERING", i)
                    .AddConstant("DIV_POS_Z", 0)
                    .AddSource(ShaderHeader)
                    .AddSource(FinalShaderSource);
                CompilePipelineShader(graphicsContext, ABufferFinalShaders[i], finalShader.Generate(), vertexShader.Generate());
            }
        }
        if (ABufferTrModvolShaders[0].Program == 0)
        {
            var modVolShader = new PvrOpenGl4Source(graphicsContext);
            modVolShader.AddConstant("MAX_PIXELS_PER_FRAGMENT", _maxLayers)
                .AddConstant("DIV_POS_Z", graphicsContext.Module.NativeDepthInterpolation ? 1 : 0)
                .AddSource(ShaderHeader)
                .AddSource(TrModvolShaderSource);
            for (int mode = 0; mode < (int)PvrGlModifierVolumeMode.ModeCount; mode++)
            {
                modVolShader.SetConstant("MV_MODE", mode);
                ABufferTrModvolShaders[mode].Gouraud = false;
                CompilePipelineShader(graphicsContext, ABufferTrModvolShaders[mode], modVolShader.Generate(), null);
            }
        }
    }

    private void MakePixelBuffer(long pixelBufferSize)
    {
        if (_pixelsBuffer == 0 || _pixelBufferSize != (long)pixelBufferSize)
        {
            long maxSize;
            PvrGl.GetInteger64v(MaxShaderStorageBlockSize, &maxSize);
            _pixelBufferSize = (long)pixelBufferSize;
            nint size = (nint)Math.Min(_pixelBufferSize, maxSize);

            if (_pixelsBuffer == 0)
                fixed (uint* pixels = &_pixelsBuffer)
                    PvrGl.GenBuffers(1, pixels);
            PvrGl.BindBuffer(ShaderStorageBuffer, _pixelsBuffer);
            PvrGl.BufferData(ShaderStorageBuffer, size, null, PvrGl.DynamicCopy);
            _allocatedPixelBufferSize = (long)size;
            PvrGl.BindBufferBase(ShaderStorageBuffer, 0, _pixelsBuffer);
            PvrGles.Check(_module);
        }
    }

    internal void InitABuffer(PvrGlGraphicsContext graphicsContext)
    {
        _initializationStarted = true;
        if (graphicsContext.OitTargets.MaxImageWidth > 0 && graphicsContext.OitTargets.MaxImageHeight > 0)
        {
            if (_pixelsPointers == 0)
                _pixelsPointers = PvrGl.CommandCache.GenTexture();
            PvrGl.ActiveTexture(PvrGl.Texture4);
            PvrGl.CommandCache.BindTexture(PvrGl.Texture2D, _pixelsPointers);
            PvrGl.CommandCache.TexParameteri(PvrGl.Texture2D, PvrGl.TextureMinFilter, PvrGl.Nearest);
            PvrGl.CommandCache.TexParameteri(PvrGl.Texture2D, PvrGl.TextureMagFilter, PvrGl.Nearest);
            PvrGl.TexStorage2D(PvrGl.Texture2D, 1, PvrGl.R32Ui, graphicsContext.OitTargets.MaxImageWidth, graphicsContext.OitTargets.MaxImageHeight);
            PvrGl.BindImageTexture(4, _pixelsPointers, 0, false, 0, ReadWrite, PvrGl.R32Ui);
            PvrGles.Check(_module);
        }

        MakePixelBuffer(graphicsContext.Module.PixelBufferSize);

        if (_atomicBuffer == 0)
        {
            fixed (uint* atomic = &_atomicBuffer)
                PvrGl.GenBuffers(1, atomic);
            PvrGl.BindBuffer(AtomicCounterBuffer, _atomicBuffer);
            PvrGl.BufferData(AtomicCounterBuffer, 4, null, PvrGl.DynamicCopy);
            PvrGl.BindBufferBase(AtomicCounterBuffer, 0, _atomicBuffer);
            int zero = 0;
            PvrGl.BufferSubData(AtomicCounterBuffer, 0, sizeof(int), &zero);
            PvrGles.Check(_module);
        }

        CompileFinalAndModVolShaders(graphicsContext);
        if (ABufferClearShader.Program == 0)
        {
            var vertexShader = new PvrOpenGl4Source(graphicsContext);
            vertexShader.AddSource(VertexShaderSource);
            var clearShader = new PvrOpenGl4Source(graphicsContext);
            clearShader.AddConstant("DIV_POS_Z", 0)
                .AddSource(ShaderHeader)
                .AddSource(ClearShaderSource);
            CompilePipelineShader(graphicsContext, ABufferClearShader, clearShader.Generate(), vertexShader.Generate());
        }
        if (_quadBuffer == null)
        {
            _quadBuffer = new PvrGlBuffer(PvrGl.ArrayBuffer, PvrGl.StaticDraw);
            float* vertices = stackalloc float[12]
            {
                -1, 1, 1,
                -1, -1, 1,
                1, 1, 1,
                1, -1, 1
            };
            _quadBuffer.Update(vertices, sizeof(float) * 12);
        }
        if (_quadIndexBuffer == null)
        {
            _quadIndexBuffer = new PvrGlBuffer(PvrGl.ElementArrayBuffer, PvrGl.StaticDraw);
            ushort* indices = stackalloc ushort[5] { 0, 1, 2, 1, 3 };
            _quadIndexBuffer.Update(indices, sizeof(ushort) * 5);
        }

        QuadVertexArray.Bind(graphicsContext, _quadBuffer, _quadIndexBuffer);
        PvrGlVertexArray.Unbind(graphicsContext);

        if (_pixelsPointers != 0)
        {
            PvrGl.CommandCache.UseProgram(ABufferClearShader.Program);
            graphicsContext.OitUniforms.Set(ABufferClearShader);
            PvrGl.CommandCache.Disable(PvrGl.DepthTest);
            PvrGl.CommandCache.Disable(PvrGl.CullFaceMode);
            PvrGl.CommandCache.Disable(PvrGl.ScissorTest);

            ABufferDrawQuad(graphicsContext);
            PvrGl.MemoryBarrier(ShaderImageAccessBarrierBit);
        }

        PvrGles.Check(_module);
    }

    internal void TermABuffer()
    {
        if (!_initializationStarted)
            return;

        List<Exception>? errors = null;
        void Release(Action release)
        {
            try { release(); }
            catch (Exception error) { (errors ??= []).Add(error); }
        }
        void DeleteBuffer(ref uint field)
        {
            uint owned = field;
            field = 0;
            if (owned != 0)
                PvrGl.DeleteBuffers(1, &owned);
        }
        void DeleteProgram(PvrGl4PipelineShader shader)
        {
            uint owned = shader.Program;
            shader.Program = 0;
            if (owned != 0)
                PvrGl.CommandCache.DeleteProgram(owned);
        }

        try
        {
            Release(ReleaseOverflowReadbacks);
            Release(() =>
            {
                uint owned = _pixelsPointers;
                _pixelsPointers = 0;
                if (owned != 0)
                    PvrGl.CommandCache.DeleteTextures(1, &owned);
            });
            Release(() => DeleteBuffer(ref _pixelsBuffer));
            Release(() => DeleteBuffer(ref _atomicBuffer));
            Release(QuadVertexArray.Term);
            Release(() =>
            {
                PvrGlBuffer? owned = _quadBuffer;
                _quadBuffer = null;
                owned?.Dispose();
            });
            Release(() =>
            {
                PvrGlBuffer? owned = _quadIndexBuffer;
                _quadIndexBuffer = null;
                owned?.Dispose();
            });
            foreach (PvrGl4PipelineShader shader in ABufferFinalShaders)
                Release(() => DeleteProgram(shader));
            Release(() => DeleteProgram(ABufferClearShader));
            foreach (PvrGl4PipelineShader shader in ABufferTrModvolShaders)
                Release(() => DeleteProgram(shader));
        }
        finally
        {
            _maxLayers = 0;
            _pixelBufferSize = 0;
            _initializationStarted = false;
        }
        if (errors is not null)
            throw new AggregateException(errors);
    }

    internal void ReshapeABuffer(PvrGlGraphicsContext graphicsContext, int width, int height)
    {
        if (_pixelsPointers != 0)
        {
            fixed (uint* pixels = &_pixelsPointers)
                PvrGl.CommandCache.DeleteTextures(1, pixels);
            _pixelsPointers = 0;
        }
        InitABuffer(graphicsContext);
    }

    private void ABufferDrawQuad(PvrGlGraphicsContext graphicsContext)
    {
        QuadVertexArray.Bind(graphicsContext, _quadBuffer!, _quadIndexBuffer);
        try
        {
            PvrGl.DrawElements(PvrGl.TriangleStrip, 5, PvrGl.UnsignedShort, 0);
        }
        finally
        {
            PvrGlVertexArray.Unbind(graphicsContext);
        }
        PvrGles.Check(_module);
    }

    internal void DrawTranslucentModVols(PvrGlGraphicsContext graphicsContext, int first, int count, bool useOpaqueGeom)
    {
        RenderContext context = graphicsContext.RenderContext!;
        if (count == 0 || context.ModTrig.Count == 0)
            return;
        CompileFinalAndModVolShaders(graphicsContext);
        SetupModvolVbo(graphicsContext);

        PvrGl.ActiveTexture(PvrGl.Texture2);
        PvrGl.BindTexture(PvrGl.Texture2D, 0);
        PvrGl.ActiveTexture(PvrGl.Texture3);
        PvrGl.BindTexture(PvrGl.Texture2D, 0);
        PvrGl.ActiveTexture(PvrGl.Texture1);
        PvrGl.BindTexture(PvrGl.Texture2D, 0);
        PvrGl.ActiveTexture(PvrGl.Texture0);
        PvrGl.CommandCache.BindTexture(PvrGl.Texture2D, 0);

        PvrGl.CommandCache.Disable(PvrGl.DepthTest);
        PvrGl.CommandCache.Disable(PvrGl.StencilTest);
        PvrGles.Check(_module);

        List<ModifierVolumeParam> parameters = useOpaqueGeom ? context.GlobalParamMvo : context.GlobalParamMvoTr;
        PvrGl.MemoryBarrier(ShaderImageAccessBarrierBit | BufferUpdateBarrierBit);
        int modBase = -1;

        for (int i = 0; i < count; i++)
        {
            ModifierVolumeParam param = parameters[first + i];
            if (param.Count == 0)
                continue;
            uint mode = param.Isp.DepthMode;
            if (param.First + param.Count > (uint)context.ModTrig.Count)
            {
                PvrRuntime.Log.Error("Corrupted translucent poly[{0}]: first {1} end {2}", i, param.First, param.First + param.Count);
                continue;
            }
            if (modBase == -1)
                modBase = (int)param.First;

            PvrGl4PipelineShader shader = ABufferTrModvolShaders[param.Isp.VolumeLast == 0 && mode > 0
                ? (int)PvrGlModifierVolumeMode.Or : (int)PvrGlModifierVolumeMode.Xor];
            PvrGl.CommandCache.UseProgram(shader.Program);
            graphicsContext.OitUniforms.Set(shader);
            PvrGles.SetCull(param.Isp.CullMode);
            PvrGles.Check(_module);
            PvrGl.MemoryBarrier(BufferUpdateBarrierBit);
            PvrGl.DrawArrays(PvrGl.Triangles, (int)param.First * 3, (int)param.Count * 3);
            PvrGles.Check(_module);

            if (mode == 1 || mode == 2)
            {
                shader = ABufferTrModvolShaders[mode == 1 ? (int)PvrGlModifierVolumeMode.Inclusion : (int)PvrGlModifierVolumeMode.Exclusion];
                PvrGl.CommandCache.UseProgram(shader.Program);
                graphicsContext.OitUniforms.Set(shader);
                PvrGl.MemoryBarrier(BufferUpdateBarrierBit);
                PvrGl.DrawArrays(PvrGl.Triangles, modBase * 3, ((int)(param.First + param.Count) - modBase) * 3);
                PvrGles.Check(_module);
                modBase = -1;
            }
        }
        SetupMainVbo(graphicsContext);
    }

    internal void CheckOverflowAndReset()
    {
        if (!_overflowReadbackReady)
        {
            _overflowReadbackAvailable = PvrGl.SupportsCounterReadback();
            _overflowReadbackReady = true;
            if (!_overflowReadbackAvailable)
                PvrRuntime.Log.Warn("OpenGL OIT counter diagnostic unavailable; rendering unchanged");
        }
        if (_overflowReadbackAvailable) CopyOverflowCounter();
        uint maxPixelIndex = 0;
        PvrGl.BufferSubData(AtomicCounterBuffer, 0, sizeof(uint), &maxPixelIndex);
    }

    private void CopyOverflowCounter()
    {
        int previousRead = 0, previousWrite = 0;
        PvrGl.GetIntegerv((int)PvrGl.CopyReadBuffer, &previousRead);
        PvrGl.GetIntegerv((int)PvrGl.CopyWriteBuffer, &previousWrite);
        try
        {
            OverflowReadback? free = null;
            foreach (var slot in OverflowReadbacks)
            {
                if (slot.Fence != 0)
                {
                    uint status = PvrGl.PollCaptureFence(slot.Fence);
                    if (status is 0x911a or 0x911c)
                    {
                        try
                        {
                            PvrGl.BindBuffer(PvrGl.CopyReadBuffer, slot.Buffer);
                            uint* value = (uint*)PvrGl.MapCounterReadback();
                            if (value == null)
                                throw new PvrRendererException("OpenGL OIT counter mapping failed");
                            uint requested;
                            try { requested = *value; }
                            finally
                            {
                                if (!PvrGl.UnmapCounterReadback())
                                    throw new PvrRendererException("OpenGL OIT counter data invalidated");
                            }
                            if (requested > slot.Capacity)
                                PvrRuntime.Log.Warn("OpenGL OIT overflow: requested {0} fragments, capacity {1}", requested, slot.Capacity);
                        }
                        finally
                        {
                            PvrGl.DeleteCaptureFence(slot.Fence);
                            slot.Fence = 0;
                        }
                    }
                    else if (status != 0x911b)
                        throw new PvrRendererException("OpenGL OIT counter fence failed");
                }
            }
            for (int i = 0; i < OverflowReadbacks.Length; i++)
            {
                int index = (_nextOverflowReadback + i) % OverflowReadbacks.Length;
                if (OverflowReadbacks[index].Fence != 0)
                    continue;
                free = OverflowReadbacks[index];
                _nextOverflowReadback = (index + 1) % OverflowReadbacks.Length;
                break;
            }
            if (free is not null)
            {
                if (free.Buffer == 0)
                {
                    uint buffer = 0;
                    PvrGl.GenBuffers(1, &buffer);
                    try
                    {
                        PvrGl.BindBuffer(PvrGl.CopyWriteBuffer, buffer);
                        PvrGl.BufferData(PvrGl.CopyWriteBuffer, sizeof(uint), null, PvrGl.DynamicCopy);
                        free.Buffer = buffer;
                        buffer = 0;
                    }
                    finally { if (buffer != 0) PvrGl.DeleteBuffers(1, &buffer); }
                }
                PvrGl.MemoryBarrier(BufferUpdateBarrierBit);
                PvrGl.BindBuffer(PvrGl.CopyReadBuffer, _atomicBuffer);
                PvrGl.BindBuffer(PvrGl.CopyWriteBuffer, free.Buffer);
                PvrGl.CopyBufferSubData(PvrGl.CopyReadBuffer, PvrGl.CopyWriteBuffer, 0, 0, sizeof(uint));
                free.Capacity = _allocatedPixelBufferSize / 16;
                free.Fence = PvrGl.CreateCaptureFence();
                if (free.Fence == 0)
                    throw new PvrRendererException("OpenGL OIT counter fence creation failed");
                PvrGl.FlushCapture();
                _overflowReadbackBusyReported = false;
            }
            else if (!_overflowReadbackBusyReported)
            {
                PvrRuntime.Log.Warn("OpenGL OIT counter diagnostic busy: sample not copied; rendering unchanged");
                _overflowReadbackBusyReported = true;
            }
        }
        finally
        {
            PvrGl.BindBuffer(PvrGl.CopyReadBuffer, (uint)previousRead);
            PvrGl.BindBuffer(PvrGl.CopyWriteBuffer, (uint)previousWrite);
        }
    }

    private void ReleaseOverflowReadbacks()
    {
        try
        {
            if (OverflowReadbacks.Any(slot => slot.Fence != 0))
                PvrGl.FinishCapture();
        }
        finally
        {
            try { ReleaseOverflowReadback(OverflowReadbacks[0]); }
            finally
            {
                try { ReleaseOverflowReadback(OverflowReadbacks[1]); }
                finally
                {
                    _overflowReadbackAvailable = _overflowReadbackReady = _overflowReadbackBusyReported = false;
                    _nextOverflowReadback = 0;
                    _allocatedPixelBufferSize = 0;
                }
            }
        }
    }

    private void ReleaseOverflowReadback(OverflowReadback slot)
    {
        try { if (slot.Fence != 0) PvrGl.DeleteCaptureFence(slot.Fence); }
        finally
        {
            slot.Fence = 0;
            uint buffer = slot.Buffer;
            slot.Buffer = 0;
            if (buffer != 0) PvrGl.DeleteBuffers(1, &buffer);
        }
    }

    internal void RenderABuffer(PvrGlGraphicsContext graphicsContext, bool lastPass)
    {
        CompileFinalAndModVolShaders(graphicsContext);
        var control = graphicsContext.RenderContext!.FbWCtrl;
        if (lastPass && graphicsContext.Module.EmulateFramebuffer && control.fb_dither != 0 && control.fb_packmode <= 3)
        {
            PvrGl.CommandCache.UseProgram(ABufferFinalShaders[1].Program);
            switch (control.fb_packmode)
            {
                case 0:
                case 3:
                    graphicsContext.OitUniforms.DitherDivisor[0] = graphicsContext.OitUniforms.DitherDivisor[1] = graphicsContext.OitUniforms.DitherDivisor[2] = 2f;
                    break;
                case 1:
                    graphicsContext.OitUniforms.DitherDivisor[0] = graphicsContext.OitUniforms.DitherDivisor[2] = 2f;
                    graphicsContext.OitUniforms.DitherDivisor[1] = 4f;
                    break;
                case 2:
                    graphicsContext.OitUniforms.DitherDivisor[0] = graphicsContext.OitUniforms.DitherDivisor[1] = graphicsContext.OitUniforms.DitherDivisor[2] = 1f;
                    break;
            }
            graphicsContext.OitUniforms.DitherDivisor[3] = 1f;
            graphicsContext.OitUniforms.Set(ABufferFinalShaders[1]);
        }
        else
        {
            PvrGl.CommandCache.UseProgram(ABufferFinalShaders[0].Program);
            graphicsContext.OitUniforms.Set(ABufferFinalShaders[0]);
        }

        PvrGl.CommandCache.Disable(PvrGl.DepthTest);
        PvrGl.CommandCache.Disable(PvrGl.CullFaceMode);
        PvrGl.CommandCache.Disable(PvrGl.ScissorTest);
        PvrGl.MemoryBarrier(ShaderImageAccessBarrierBit | BufferUpdateBarrierBit);
        PvrGl.CommandCache.Disable(PvrGl.Blend);
        ABufferDrawQuad(graphicsContext);
        PvrGl.ActiveTexture(PvrGl.Texture0);
        MakePixelBuffer(graphicsContext.Module.PixelBufferSize);
        PvrGles.Check(_module);
    }
}
