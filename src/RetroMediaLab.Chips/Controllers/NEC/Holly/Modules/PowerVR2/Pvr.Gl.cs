using System.Runtime.InteropServices;
using System.Text;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal sealed unsafe class PvrGl
{
    internal const int Alpha = 0x1906;
    internal const int Always = 0x0207;
    internal const int ArrayBuffer = 0x8892;
    internal const int Back = 0x0405;
    internal const int Blend = 0x0be2;
    internal const int ClampToEdge = 0x812f;
    internal const int ColorAttachment0 = 0x8ce0;
    internal const int ColorBufferBit = 0x4000;
    internal const int CompileStatus = 0x8b81;
    internal const int CullFaceMode = 0x0b44;
    internal const int DebugSeverityHigh = 0x9146;
    internal const int DebugSeverityLow = 0x9148;
    internal const int DebugSeverityMedium = 0x9147;
    internal const int DebugSeverityNotification = 0x826b;
    internal const int Depth24Stencil8 = 0x88f0;
    internal const int Depth24Stencil8Oes = 0x88f0;
    internal const int Depth32fStencil8 = 0x8cad;
    internal const int DepthAttachment = 0x8d00;
    internal const int DepthBufferBit = 0x0100;
    internal const int DepthComponent = 0x1902;
    internal const int DepthComponent16 = 0x81a5;
    internal const int DepthComponent24Oes = 0x81a6;
    internal const int DepthStencilAttachment = 0x821a;
    internal const int DepthTest = 0x0b71;
    internal const int DrawFramebuffer = 0x8ca9;
    internal const int DstAlpha = 0x0304;
    internal const int DstColor = 0x0306;
    internal const int DynamicCopy = 0x88ea;
    internal const int ElementArrayBuffer = 0x8893;
    internal const int Equal = 0x0202;
    internal const int Extensions = 0x1f03;
    internal const int Fastest = 0x1101;
    internal const int Float = 0x1406;
    internal const int FragmentShader = 0x8b30;
    internal const int Framebuffer = 0x8d40;
    internal const int FramebufferBinding = 0x8ca6;
    internal const int FramebufferComplete = 0x8cd5;
    internal const int Front = 0x0404;
    internal const int GenerateMipmapHint = 0x8192;
    internal const int Gequal = 0x0206;
    internal const int Greater = 0x0204;
    internal const int HighFloat = 0x8df2;
    internal const int ImplementationColorReadFormat = 0x8b9b;
    internal const int ImplementationColorReadType = 0x8b9a;
    internal const int InfoLogLength = 0x8b84;
    internal const int Invert = 0x150a;
    internal const int Keep = 0x1e00;
    internal const int LastVertexConvention = 0x8e4e;
    internal const int Lequal = 0x0203;
    internal const int Less = 0x0201;
    internal const int Linear = 0x2601;
    internal const int LinearMipmapLinear = 0x2703;
    internal const int LinearMipmapNearest = 0x2701;
    internal const int LinkStatus = 0x8b82;
    internal const int MirroredRepeat = 0x8370;
    internal const int Nearest = 0x2600;
    internal const int Never = 0x0200;
    internal const int NoError = 0x0000;
    internal const int None = 0x0000;
    internal const int Notequal = 0x0205;
    internal const int NumExtensions = 0x821d;
    internal const int One = 0x0001;
    internal const int OneMinusDstAlpha = 0x0305;
    internal const int OneMinusDstColor = 0x0307;
    internal const int OneMinusSrcAlpha = 0x0303;
    internal const int OneMinusSrcColor = 0x0301;
    internal const int PackAlignment = 0x0d05;
    internal const int PixelPackBuffer = 0x88eb;
    internal const int PixelPackBufferBinding = 0x88ed;
    internal const uint CopyReadBuffer = 0x8f36;
    internal const uint CopyWriteBuffer = 0x8f37;
    internal const int ReadFramebufferBinding = 0x8caa;
    internal const int DrawFramebufferBinding = 0x8ca6;
    internal const int ViewportState = 0x0ba2;
    internal const int Bgra = 0x80e1;
    internal const int PrimitiveRestart = 0x8f9d;
    internal const int R32Ui = 0x8236;
    internal const int ReadFramebuffer = 0x8ca8;
    internal const int Red = 0x1903;
    internal const int Renderbuffer = 0x8d41;
    internal const int Renderer = 0x1f01;
    internal const int Repeat = 0x2901;
    internal const int Replace = 0x1e01;
    internal const int Rgb = 0x1907;
    internal const int Rgb565 = 0x8d62;
    internal const int Rgb5A1 = 0x8057;
    internal const int Rgb8 = 0x8051;
    internal const int Rgba = 0x1908;
    internal const int Rgba4 = 0x8056;
    internal const int ScissorTest = 0x0c11;
    internal const int SrcAlpha = 0x0302;
    internal const int SrcColor = 0x0300;
    internal const int StaticDraw = 0x88e4;
    internal const int StencilAttachment = 0x8d20;
    internal const int StencilBufferBit = 0x0400;
    internal const int StencilTest = 0x0b90;
    internal const int StreamDraw = 0x88e0;
    internal const int Texture0 = 0x84c0;
    internal const int Texture1 = 0x84c1;
    internal const int Texture2 = 0x84c2;
    internal const int Texture2D = 0x0de1;
    internal const int Texture3 = 0x84c3;
    internal const int Texture4 = 0x84c4;
    internal const int Texture5 = 0x84c5;
    internal const int Texture6 = 0x84c6;
    internal const int TextureLodBias = 0x8501;
    internal const int TextureMagFilter = 0x2800;
    internal const int TextureMaxAnisotropy = 0x84fe;
    internal const int TextureMinFilter = 0x2801;
    internal const int TextureWrapS = 0x2802;
    internal const int TextureWrapT = 0x2803;
    internal const int TriangleStrip = 0x0005;
    internal const int Triangles = 0x0004;
    internal const int UnpackAlignment = 0x0cf5;
    internal const int UnsignedByte = 0x1401;
    internal const int UnsignedInt = 0x1405;
    internal const int UnsignedShort = 0x1403;
    internal const int UnsignedShort4444 = 0x8033;
    internal const int UnsignedShort5551 = 0x8034;
    internal const int UnsignedShort565 = 0x8363;
    internal const int Vendor = 0x1f00;
    internal const int Version = 0x1f02;
    internal const int VertexShader = 0x8b31;
    internal const int Zero = 0x0000;

    [ThreadStatic]
    private static PvrGl? _current;

    private readonly Func<string, nint> _resolve;
    private nint _ActiveTexture;
    private nint _AttachShader;
    private nint _BindAttribLocation;
    private nint _BindBuffer;
    private nint _BindBufferBase;
    private nint _BindFragDataLocation;
    private nint _BindFramebuffer;
    private nint _BindImageTexture;
    private nint _BindRenderbuffer;
    private nint _BindSampler;
    private nint _BindTexture;
    private nint _BindVertexArray;
    private nint _BlendFunc;
    private nint _BlitFramebuffer;
    private nint _BufferData;
    private nint _BufferSubData;
    private nint _CopyBufferSubData;
    private nint _CheckFramebufferStatus;
    private nint _Clear;
    private nint _ClearColor;
    private nint _ClearDepthf;
    private nint _ClearDepth;
    private nint _ClearStencil;
    private nint _ColorMask;
    private nint _CompileShader;
    private nint _CreateProgram;
    private nint _CreateShader;
    private nint _CullFace;
    private nint _DeleteBuffers;
    private nint _DeleteFramebuffers;
    private nint _DeleteProgram;
    private nint _DeleteRenderbuffers;
    private nint _DeleteSamplers;
    private nint _DeleteShader;
    private nint _DeleteTextures;
    private nint _DeleteVertexArrays;
    private nint _DepthFunc;
    private nint _DepthMask;
    private nint _DetachShader;
    private nint _Disable;
    private nint _DisableVertexAttribArray;
    private nint _DrawArrays;
    private nint _DrawElements;
    private nint _Enable;
    private nint _EnableVertexAttribArray;
    private nint _FramebufferRenderbuffer;
    private nint _FramebufferTexture2D;
    private nint _GenBuffers;
    private nint _GenFramebuffers;
    private nint _GenRenderbuffers;
    private nint _GenSamplers;
    private nint _GenTextures;
    private nint _GenVertexArrays;
    private nint _GenerateMipmap;
    private nint _GetError;
    private nint _GetFloatv;
    private nint _GetInteger64v;
    private nint _GetIntegerv;
    private nint _GetProgramInfoLog;
    private nint _GetProgramiv;
    private nint _GetShaderInfoLog;
    private nint _GetShaderPrecisionFormat;
    private nint _GetShaderiv;
    private nint _GetString;
    private nint _GetStringi;
    private nint _GetUniformLocation;
    private nint _Hint;
    private nint _IsProgram;
    private nint _LinkProgram;
    private nint _MemoryBarrier;
    private nint _PixelStorei;
    private nint _PrimitiveRestartIndex;
    private nint _ProvokingVertex;
    private nint _ReadPixels;
    private nint _FenceSync;
    private nint _WaitSync;
    private nint _Finish;
    private nint _ClientWaitSync;
    private nint _MapBufferRange;
    private nint _UnmapBuffer;
    private nint _DeleteSync;
    private nint _Flush;
    private nint _RenderbufferStorage;
    private nint _SamplerParameterf;
    private nint _SamplerParameteri;
    private nint _Scissor;
    private nint _ShaderSource;
    private nint _StencilFunc;
    private nint _StencilMask;
    private nint _StencilOp;
    private nint _TexImage2D;
    private nint _TexParameterf;
    private nint _TexParameterfv;
    private nint _TexParameteri;
    private nint _TexStorage2D;
    private nint _TexSubImage2D;
    private nint _Uniform1f;
    private nint _Uniform1i;
    private nint _Uniform1iv;
    private nint _Uniform2fv;
    private nint _Uniform2iv;
    private nint _Uniform3fv;
    private nint _Uniform4f;
    private nint _Uniform4fv;
    private nint _UniformMatrix4fv;
    private nint _UseProgram;
    private nint _VertexAttribPointer;
    private nint _Viewport;

    private readonly PvrGlCache _commandCache = new();
    internal static PvrGlCache CommandCache => Current._commandCache;

    private PvrGl(Func<string, nint> resolve) => _resolve = resolve;

    internal static PvrGl Bind(Func<string, nint> resolve) => _current = new PvrGl(resolve);

    internal static void Release(PvrGl? binding)
    {
        if (ReferenceEquals(_current, binding))
        {
            try
            {
                binding?._commandCache.Reset();
            }
            finally
            {
                _current = null;
            }
        }
    }

    private static PvrGl Current =>
        _current ?? throw new InvalidOperationException("No PowerVR2 OpenGL context is bound to the current thread.");

    private nint Lookup(ref nint address, string name) => address != 0 ? address : address = _resolve(name);

    private nint Require(ref nint address, string name)
    {
        nint entry = Lookup(ref address, name);
        if (entry == 0)
            throw new EntryPointNotFoundException(name);
        return entry;
    }

    internal static bool HasGenVertexArrays
    {
        get
        {
            var api = Current;
            return api.Lookup(ref api._GenVertexArrays, "glGenVertexArrays") != 0;
        }
    }

    internal static void Check(PvrGraphicsModule module) => module.Verify(GetError() == NoError);

    internal static void ActiveTexture(uint texture)
    {
        var api = Current;
        ((delegate* unmanaged<uint, void>)api.Require(ref api._ActiveTexture, "glActiveTexture"))(texture);
    }

    internal static void AttachShader(uint program, uint shader)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, void>)api.Require(ref api._AttachShader, "glAttachShader"))(program, shader);
    }

    internal static void BindAttribLocation(uint program, uint index, string name)
    {
        var api = Current;
        byte[] encoded = Encoding.UTF8.GetBytes(name + '\0');
        fixed (byte* utf8 = encoded)
        {
            ((delegate* unmanaged<uint, uint, byte*, void>)api.Require(ref api._BindAttribLocation, "glBindAttribLocation"))(program, index, utf8);
        }
    }

    internal static void BindBuffer(uint target, uint buffer)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, void>)api.Require(ref api._BindBuffer, "glBindBuffer"))(target, buffer);
    }

    internal static void BindBufferBase(uint target, uint index, uint buffer)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, uint, void>)api.Require(ref api._BindBufferBase, "glBindBufferBase"))(target, index, buffer);
    }

    internal static void BindFragDataLocation(uint program, uint color, string name)
    {
        var api = Current;
        byte[] encoded = Encoding.UTF8.GetBytes(name + '\0');
        fixed (byte* utf8 = encoded)
        {
            ((delegate* unmanaged<uint, uint, byte*, void>)api.Require(ref api._BindFragDataLocation, "glBindFragDataLocation"))(program, color, utf8);
        }
    }

    internal static void BindFramebuffer(uint target, uint framebuffer)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, void>)api.Require(ref api._BindFramebuffer, "glBindFramebuffer"))(target, framebuffer);
    }

    internal static void BindImageTexture(uint unit, uint texture, int level, bool layered, int layer, uint access, uint format)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, int, byte, int, uint, uint, void>)api.Require(ref api._BindImageTexture, "glBindImageTexture"))(unit, texture, level, (byte)(layered ? 1 : 0), layer, access, format);
    }

    internal static void BindRenderbuffer(uint target, uint renderbuffer)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, void>)api.Require(ref api._BindRenderbuffer, "glBindRenderbuffer"))(target, renderbuffer);
    }

    internal static void BindSampler(uint unit, uint sampler)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, void>)api.Require(ref api._BindSampler, "glBindSampler"))(unit, sampler);
    }

    internal static void BindTexture(uint target, uint texture)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, void>)api.Require(ref api._BindTexture, "glBindTexture"))(target, texture);
    }

    internal static void BindVertexArray(uint array)
    {
        var api = Current;
        ((delegate* unmanaged<uint, void>)api.Require(ref api._BindVertexArray, "glBindVertexArray"))(array);
    }

    internal static void BlendFunc(uint source, uint destination)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, void>)api.Require(ref api._BlendFunc, "glBlendFunc"))(source, destination);
    }

    internal static void BlitFramebuffer(int sourceX0, int sourceY0, int sourceX1, int sourceY1, int destinationX0, int destinationY0, int destinationX1, int destinationY1, uint mask, uint filter)
    {
        var api = Current;
        ((delegate* unmanaged<int, int, int, int, int, int, int, int, uint, uint, void>)api.Require(ref api._BlitFramebuffer, "glBlitFramebuffer"))(sourceX0, sourceY0, sourceX1, sourceY1, destinationX0, destinationY0, destinationX1, destinationY1, mask, filter);
    }

    internal static void BufferData(uint target, nint size, void* data, uint usage)
    {
        var api = Current;
        ((delegate* unmanaged<uint, nint, void*, uint, void>)api.Require(ref api._BufferData, "glBufferData"))(target, size, data, usage);
    }

    internal static void BufferSubData(uint target, nint offset, nint size, void* data)
    {
        var api = Current;
        ((delegate* unmanaged<uint, nint, nint, void*, void>)api.Require(ref api._BufferSubData, "glBufferSubData"))(target, offset, size, data);
    }

    internal static void CopyBufferSubData(uint read, uint write, nint readOffset, nint writeOffset, nint size)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, nint, nint, nint, void>)api.Require(ref api._CopyBufferSubData,
            "glCopyBufferSubData"))(read, write, readOffset, writeOffset, size);
    }

    internal static uint CheckFramebufferStatus(uint target)
    {
        var api = Current;
        return ((delegate* unmanaged<uint, uint>)api.Require(ref api._CheckFramebufferStatus, "glCheckFramebufferStatus"))(target);
    }

    internal static void Clear(uint mask)
    {
        var api = Current;
        ((delegate* unmanaged<uint, void>)api.Require(ref api._Clear, "glClear"))(mask);
    }

    internal static void ClearColor(float red, float green, float blue, float alpha)
    {
        var api = Current;
        ((delegate* unmanaged<float, float, float, float, void>)api.Require(ref api._ClearColor, "glClearColor"))(red, green, blue, alpha);
    }

    internal static void ClearDepthf(float depth)
    {
        var api = Current;
        if (api.Lookup(ref api._ClearDepthf, "glClearDepthf") == 0)
        {
            ClearDepth(depth);
            return;
        }

        ((delegate* unmanaged<float, void>)api.Require(ref api._ClearDepthf, "glClearDepthf"))(depth);
    }

    private static void ClearDepth(double depth)
    {
        var api = Current;
        ((delegate* unmanaged<double, void>)api.Require(ref api._ClearDepth, "glClearDepth"))(depth);
    }

    internal static void ClearStencil(int stencil)
    {
        var api = Current;
        ((delegate* unmanaged<int, void>)api.Require(ref api._ClearStencil, "glClearStencil"))(stencil);
    }

    internal static void ColorMask(byte red, byte green, byte blue, byte alpha)
    {
        var api = Current;
        ((delegate* unmanaged<byte, byte, byte, byte, void>)api.Require(ref api._ColorMask, "glColorMask"))(red, green, blue, alpha);
    }

    internal static void CompileShader(uint shader)
    {
        var api = Current;
        ((delegate* unmanaged<uint, void>)api.Require(ref api._CompileShader, "glCompileShader"))(shader);
    }

    internal static uint CreateProgram()
    {
        var api = Current;
        return ((delegate* unmanaged<uint>)api.Require(ref api._CreateProgram, "glCreateProgram"))();
    }

    internal static uint CreateShader(uint type)
    {
        var api = Current;
        return ((delegate* unmanaged<uint, uint>)api.Require(ref api._CreateShader, "glCreateShader"))(type);
    }

    internal static void CullFace(uint mode)
    {
        var api = Current;
        ((delegate* unmanaged<uint, void>)api.Require(ref api._CullFace, "glCullFace"))(mode);
    }

    internal static void DeleteBuffers(int count, uint* buffers)
    {
        var api = Current;
        ((delegate* unmanaged<int, uint*, void>)api.Require(ref api._DeleteBuffers, "glDeleteBuffers"))(count, buffers);
    }

    internal static void DeleteFramebuffers(int count, uint* framebuffers)
    {
        var api = Current;
        ((delegate* unmanaged<int, uint*, void>)api.Require(ref api._DeleteFramebuffers, "glDeleteFramebuffers"))(count, framebuffers);
    }

    internal static void DeleteProgram(uint program)
    {
        var api = Current;
        ((delegate* unmanaged<uint, void>)api.Require(ref api._DeleteProgram, "glDeleteProgram"))(program);
    }

    internal static void DeleteRenderbuffers(int count, uint* renderbuffers)
    {
        var api = Current;
        ((delegate* unmanaged<int, uint*, void>)api.Require(ref api._DeleteRenderbuffers, "glDeleteRenderbuffers"))(count, renderbuffers);
    }

    internal static void DeleteSamplers(int count, uint* samplers)
    {
        var api = Current;
        ((delegate* unmanaged<int, uint*, void>)api.Require(ref api._DeleteSamplers, "glDeleteSamplers"))(count, samplers);
    }

    internal static void DeleteShader(uint shader)
    {
        var api = Current;
        ((delegate* unmanaged<uint, void>)api.Require(ref api._DeleteShader, "glDeleteShader"))(shader);
    }

    internal static void DeleteTextures(int count, uint* textures)
    {
        var api = Current;
        ((delegate* unmanaged<int, uint*, void>)api.Require(ref api._DeleteTextures, "glDeleteTextures"))(count, textures);
    }

    internal static void DeleteVertexArrays(int count, uint* arrays)
    {
        var api = Current;
        ((delegate* unmanaged<int, uint*, void>)api.Require(ref api._DeleteVertexArrays, "glDeleteVertexArrays"))(count, arrays);
    }

    internal static void DepthFunc(uint function)
    {
        var api = Current;
        ((delegate* unmanaged<uint, void>)api.Require(ref api._DepthFunc, "glDepthFunc"))(function);
    }

    internal static void DepthMask(byte flag)
    {
        var api = Current;
        ((delegate* unmanaged<byte, void>)api.Require(ref api._DepthMask, "glDepthMask"))(flag);
    }

    internal static void DetachShader(uint program, uint shader)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, void>)api.Require(ref api._DetachShader, "glDetachShader"))(program, shader);
    }

    internal static void Disable(uint capability)
    {
        var api = Current;
        ((delegate* unmanaged<uint, void>)api.Require(ref api._Disable, "glDisable"))(capability);
    }

    internal static void DisableVertexAttribArray(uint index)
    {
        var api = Current;
        ((delegate* unmanaged<uint, void>)api.Require(ref api._DisableVertexAttribArray, "glDisableVertexAttribArray"))(index);
    }

    internal static void DrawArrays(uint mode, int first, int count)
    {
        var api = Current;
        ((delegate* unmanaged<uint, int, int, void>)api.Require(ref api._DrawArrays, "glDrawArrays"))(mode, first, count);
    }

    internal static void DrawElements(uint mode, int count, uint type, nint indices)
    {
        var api = Current;
        ((delegate* unmanaged<uint, int, uint, nint, void>)api.Require(ref api._DrawElements, "glDrawElements"))(mode, count, type, indices);
    }

    internal static void Enable(uint capability)
    {
        var api = Current;
        ((delegate* unmanaged<uint, void>)api.Require(ref api._Enable, "glEnable"))(capability);
    }

    internal static void EnableVertexAttribArray(uint index)
    {
        var api = Current;
        ((delegate* unmanaged<uint, void>)api.Require(ref api._EnableVertexAttribArray, "glEnableVertexAttribArray"))(index);
    }

    internal static void FramebufferRenderbuffer(uint target, uint attachment, uint renderbufferTarget, uint renderbuffer)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, uint, uint, void>)api.Require(ref api._FramebufferRenderbuffer, "glFramebufferRenderbuffer"))(target, attachment, renderbufferTarget, renderbuffer);
    }

    internal static void FramebufferTexture2D(uint target, uint attachment, uint textureTarget, uint texture, int level)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, uint, uint, int, void>)api.Require(ref api._FramebufferTexture2D, "glFramebufferTexture2D"))(target, attachment, textureTarget, texture, level);
    }

    internal static void GenBuffers(int count, uint* buffers)
    {
        var api = Current;
        ((delegate* unmanaged<int, uint*, void>)api.Require(ref api._GenBuffers, "glGenBuffers"))(count, buffers);
    }

    internal static void GenFramebuffers(int count, uint* framebuffers)
    {
        var api = Current;
        ((delegate* unmanaged<int, uint*, void>)api.Require(ref api._GenFramebuffers, "glGenFramebuffers"))(count, framebuffers);
    }

    internal static void GenRenderbuffers(int count, uint* renderbuffers)
    {
        var api = Current;
        ((delegate* unmanaged<int, uint*, void>)api.Require(ref api._GenRenderbuffers, "glGenRenderbuffers"))(count, renderbuffers);
    }

    internal static void GenSamplers(int count, uint* samplers)
    {
        var api = Current;
        ((delegate* unmanaged<int, uint*, void>)api.Require(ref api._GenSamplers, "glGenSamplers"))(count, samplers);
    }

    internal static void GenTextures(int count, uint* textures)
    {
        var api = Current;
        ((delegate* unmanaged<int, uint*, void>)api.Require(ref api._GenTextures, "glGenTextures"))(count, textures);
    }

    internal static void GenVertexArrays(int count, uint* arrays)
    {
        var api = Current;
        ((delegate* unmanaged<int, uint*, void>)api.Require(ref api._GenVertexArrays, "glGenVertexArrays"))(count, arrays);
    }

    internal static void GenerateMipmap(uint target)
    {
        var api = Current;
        ((delegate* unmanaged<uint, void>)api.Require(ref api._GenerateMipmap, "glGenerateMipmap"))(target);
    }

    internal static uint GetError()
    {
        var api = Current;
        return ((delegate* unmanaged<uint>)api.Require(ref api._GetError, "glGetError"))();
    }

    internal static void GetFloatv(uint name, float* values)
    {
        var api = Current;
        ((delegate* unmanaged<uint, float*, void>)api.Require(ref api._GetFloatv, "glGetFloatv"))(name, values);
    }

    internal static void GetInteger64v(uint name, long* values)
    {
        var api = Current;
        ((delegate* unmanaged<uint, long*, void>)api.Require(ref api._GetInteger64v, "glGetInteger64v"))(name, values);
    }

    internal static void GetIntegerv(uint name, int* values)
    {
        var api = Current;
        ((delegate* unmanaged<uint, int*, void>)api.Require(ref api._GetIntegerv, "glGetIntegerv"))(name, values);
    }

    internal static void GetProgramInfoLog(uint program, int capacity, int* length, byte* message)
    {
        var api = Current;
        ((delegate* unmanaged<uint, int, int*, byte*, void>)api.Require(ref api._GetProgramInfoLog, "glGetProgramInfoLog"))(program, capacity, length, message);
    }

    internal static void GetProgramiv(uint program, uint name, int* values)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, int*, void>)api.Require(ref api._GetProgramiv, "glGetProgramiv"))(program, name, values);
    }

    internal static void GetShaderInfoLog(uint shader, int capacity, int* length, byte* message)
    {
        var api = Current;
        ((delegate* unmanaged<uint, int, int*, byte*, void>)api.Require(ref api._GetShaderInfoLog, "glGetShaderInfoLog"))(shader, capacity, length, message);
    }

    internal static void GetShaderPrecisionFormat(uint shaderType, uint precisionType, int* range, int* precision)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, int*, int*, void>)api.Require(ref api._GetShaderPrecisionFormat, "glGetShaderPrecisionFormat"))(shaderType, precisionType, range, precision);
    }

    internal static void GetShaderiv(uint shader, uint name, int* values)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, int*, void>)api.Require(ref api._GetShaderiv, "glGetShaderiv"))(shader, name, values);
    }

    internal static string? GetString(uint name)
    {
        var api = Current;
        return Marshal.PtrToStringUTF8(((delegate* unmanaged<uint, nint>)api.Require(ref api._GetString, "glGetString"))(name));
    }

    internal static string? GetStringi(uint name, uint index)
    {
        var api = Current;
        return Marshal.PtrToStringUTF8(((delegate* unmanaged<uint, uint, nint>)api.Require(ref api._GetStringi, "glGetStringi"))(name, index));
    }

    internal static int GetUniformLocation(uint program, string name)
    {
        var api = Current;
        byte[] encoded = Encoding.UTF8.GetBytes(name + '\0');
        fixed (byte* utf8 = encoded)
        {
            return ((delegate* unmanaged<uint, byte*, int>)api.Require(ref api._GetUniformLocation, "glGetUniformLocation"))(program, utf8);
        }
    }

    internal static void Hint(uint target, uint mode)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, void>)api.Require(ref api._Hint, "glHint"))(target, mode);
    }

    internal static byte IsProgram(uint program)
    {
        var api = Current;
        return ((delegate* unmanaged<uint, byte>)api.Require(ref api._IsProgram, "glIsProgram"))(program);
    }

    internal static void LinkProgram(uint program)
    {
        var api = Current;
        ((delegate* unmanaged<uint, void>)api.Require(ref api._LinkProgram, "glLinkProgram"))(program);
    }

    internal static void MemoryBarrier(uint barriers)
    {
        var api = Current;
        ((delegate* unmanaged<uint, void>)api.Require(ref api._MemoryBarrier, "glMemoryBarrier"))(barriers);
    }

    internal static void PixelStorei(uint name, int value)
    {
        var api = Current;
        ((delegate* unmanaged<uint, int, void>)api.Require(ref api._PixelStorei, "glPixelStorei"))(name, value);
    }

    internal static void PrimitiveRestartIndex(uint index)
    {
        var api = Current;
        ((delegate* unmanaged<uint, void>)api.Require(ref api._PrimitiveRestartIndex, "glPrimitiveRestartIndex"))(index);
    }

    internal static void ProvokingVertex(uint mode)
    {
        var api = Current;
        ((delegate* unmanaged<uint, void>)api.Require(ref api._ProvokingVertex, "glProvokingVertex"))(mode);
    }

    internal static bool SupportsCaptureFence()
    {
        var api = Current;
        return api.Lookup(ref api._FenceSync, "glFenceSync") != 0
            && api.Lookup(ref api._DeleteSync, "glDeleteSync") != 0
            && api.Lookup(ref api._Flush, "glFlush") != 0;
    }

    private const uint SyncGpuCommandsComplete = 0x9117;

    internal static bool SupportsSharedCaptureReturn()
    {
        var api = Current;
        return SupportsCaptureFence()
            && api.Lookup(ref api._WaitSync, "glWaitSync") != 0
            && api.Lookup(ref api._Finish, "glFinish") != 0;
    }

    internal static void WaitCaptureFence(nint fence) =>
        ((delegate* unmanaged<nint, uint, ulong, void>)Current._WaitSync)(fence, 0, ulong.MaxValue);

    internal static void FinishCapture() => ((delegate* unmanaged<void>)Current._Finish)();

    internal static bool SupportsPackReadback(PvrGlGraphicsContext context)
    {
        var api = Current;
        return !context.IsGles() && context.GetMajorVersion() >= 3 && SupportsCaptureFence()
            && api.Lookup(ref api._ClientWaitSync, "glClientWaitSync") != 0
            && api.Lookup(ref api._MapBufferRange, "glMapBufferRange") != 0
            && api.Lookup(ref api._UnmapBuffer, "glUnmapBuffer") != 0;
    }

    internal static uint PollCaptureFence(nint fence) =>
        ((delegate* unmanaged<nint, uint, ulong, uint>)Current._ClientWaitSync)(fence, 0, 0);

    internal static bool SupportsCounterReadback()
    {
        var api = Current;
        return SupportsCaptureFence()
            && api.Lookup(ref api._ClientWaitSync, "glClientWaitSync") != 0
            && api.Lookup(ref api._MapBufferRange, "glMapBufferRange") != 0
            && api.Lookup(ref api._UnmapBuffer, "glUnmapBuffer") != 0
            && api.Lookup(ref api._CopyBufferSubData, "glCopyBufferSubData") != 0
            && api.Lookup(ref api._Finish, "glFinish") != 0;
    }

    internal static void* MapCounterReadback() =>
        ((delegate* unmanaged<uint, nint, nint, uint, void*>)Current._MapBufferRange)(CopyReadBuffer, 0, sizeof(uint), 1);

    internal static bool UnmapCounterReadback() =>
        ((delegate* unmanaged<uint, byte>)Current._UnmapBuffer)(CopyReadBuffer) != 0;

    internal static void* MapPackReadback(int length) =>
        ((delegate* unmanaged<uint, nint, nint, uint, void*>)Current._MapBufferRange)(PixelPackBuffer, 0, length, 1);

    internal static bool UnmapPackReadback() =>
        ((delegate* unmanaged<uint, byte>)Current._UnmapBuffer)(PixelPackBuffer) != 0;

    internal static nint CreateCaptureFence() =>
        ((delegate* unmanaged<uint, uint, nint>)Current._FenceSync)(SyncGpuCommandsComplete, 0);

    internal static void DeleteCaptureFence(nint fence) =>
        ((delegate* unmanaged<nint, void>)Current._DeleteSync)(fence);

    internal static void FlushCapture() =>
        ((delegate* unmanaged<void>)Current._Flush)();

    internal static void ReadPixels(int x, int y, int width, int height, uint format, uint type, void* pixels)
    {
        var api = Current;
        ((delegate* unmanaged<int, int, int, int, uint, uint, void*, void>)api.Require(ref api._ReadPixels, "glReadPixels"))(x, y, width, height, format, type, pixels);
    }

    internal static void RenderbufferStorage(uint target, uint format, int width, int height)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, int, int, void>)api.Require(ref api._RenderbufferStorage, "glRenderbufferStorage"))(target, format, width, height);
    }

    internal static void SamplerParameterf(uint sampler, uint name, float value)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, float, void>)api.Require(ref api._SamplerParameterf, "glSamplerParameterf"))(sampler, name, value);
    }

    internal static void SamplerParameteri(uint sampler, uint name, int value)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, int, void>)api.Require(ref api._SamplerParameteri, "glSamplerParameteri"))(sampler, name, value);
    }

    internal static void Scissor(int x, int y, int width, int height)
    {
        var api = Current;
        ((delegate* unmanaged<int, int, int, int, void>)api.Require(ref api._Scissor, "glScissor"))(x, y, width, height);
    }

    internal static void ShaderSource(uint shader, string source)
    {
        var api = Current;
        byte[] encoded = Encoding.UTF8.GetBytes(source + '\0');
        fixed (byte* utf8 = encoded)
        {
            byte* text = utf8;
            ((delegate* unmanaged<uint, int, byte**, int*, void>)api.Require(ref api._ShaderSource, "glShaderSource"))(shader, 1, &text, null);
        }
    }

    internal static void StencilFunc(uint function, int reference, uint mask)
    {
        var api = Current;
        ((delegate* unmanaged<uint, int, uint, void>)api.Require(ref api._StencilFunc, "glStencilFunc"))(function, reference, mask);
    }

    internal static void StencilMask(uint mask)
    {
        var api = Current;
        ((delegate* unmanaged<uint, void>)api.Require(ref api._StencilMask, "glStencilMask"))(mask);
    }

    internal static void StencilOp(uint stencilFail, uint depthFail, uint depthPass)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, uint, void>)api.Require(ref api._StencilOp, "glStencilOp"))(stencilFail, depthFail, depthPass);
    }

    internal static void TexImage2D(uint target, int level, uint internalFormat, int width, int height, int border, uint format, uint type, void* pixels)
    {
        var api = Current;
        ((delegate* unmanaged<uint, int, int, int, int, int, uint, uint, void*, void>)api.Require(ref api._TexImage2D, "glTexImage2D"))(target, level, (int)internalFormat, width, height, border, format, type, pixels);
    }

    internal static void TexParameterf(uint target, uint name, float value)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, float, void>)api.Require(ref api._TexParameterf, "glTexParameterf"))(target, name, value);
    }

    internal static void TexParameterfv(uint target, uint name, float* values)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, float*, void>)api.Require(ref api._TexParameterfv, "glTexParameterfv"))(target, name, values);
    }

    internal static void TexParameteri(uint target, uint name, int value)
    {
        var api = Current;
        ((delegate* unmanaged<uint, uint, int, void>)api.Require(ref api._TexParameteri, "glTexParameteri"))(target, name, value);
    }

    internal static void TexStorage2D(uint target, int levels, uint internalFormat, int width, int height)
    {
        var api = Current;
        ((delegate* unmanaged<uint, int, uint, int, int, void>)api.Require(ref api._TexStorage2D, "glTexStorage2D"))(target, levels, internalFormat, width, height);
    }

    internal static void TexSubImage2D(uint target, int level, int x, int y, int width, int height, uint format, uint type, void* pixels)
    {
        var api = Current;
        ((delegate* unmanaged<uint, int, int, int, int, int, uint, uint, void*, void>)api.Require(ref api._TexSubImage2D, "glTexSubImage2D"))(target, level, x, y, width, height, format, type, pixels);
    }

    internal static void Uniform1f(int location, float value)
    {
        var api = Current;
        ((delegate* unmanaged<int, float, void>)api.Require(ref api._Uniform1f, "glUniform1f"))(location, value);
    }

    internal static void Uniform1i(int location, int value)
    {
        var api = Current;
        ((delegate* unmanaged<int, int, void>)api.Require(ref api._Uniform1i, "glUniform1i"))(location, value);
    }

    internal static void Uniform1iv(int location, int count, int* values)
    {
        var api = Current;
        ((delegate* unmanaged<int, int, int*, void>)api.Require(ref api._Uniform1iv, "glUniform1iv"))(location, count, values);
    }

    internal static void Uniform2fv(int location, int count, float* values)
    {
        var api = Current;
        ((delegate* unmanaged<int, int, float*, void>)api.Require(ref api._Uniform2fv, "glUniform2fv"))(location, count, values);
    }

    internal static void Uniform2iv(int location, int count, int* values)
    {
        var api = Current;
        ((delegate* unmanaged<int, int, int*, void>)api.Require(ref api._Uniform2iv, "glUniform2iv"))(location, count, values);
    }

    internal static void Uniform3fv(int location, int count, float* values)
    {
        var api = Current;
        ((delegate* unmanaged<int, int, float*, void>)api.Require(ref api._Uniform3fv, "glUniform3fv"))(location, count, values);
    }

    internal static void Uniform4f(int location, float x, float y, float z, float w)
    {
        var api = Current;
        ((delegate* unmanaged<int, float, float, float, float, void>)api.Require(ref api._Uniform4f, "glUniform4f"))(location, x, y, z, w);
    }

    internal static void Uniform4fv(int location, int count, float* values)
    {
        var api = Current;
        ((delegate* unmanaged<int, int, float*, void>)api.Require(ref api._Uniform4fv, "glUniform4fv"))(location, count, values);
    }

    internal static void UniformMatrix4fv(int location, int count, byte transpose, float* values)
    {
        var api = Current;
        ((delegate* unmanaged<int, int, byte, float*, void>)api.Require(ref api._UniformMatrix4fv, "glUniformMatrix4fv"))(location, count, transpose, values);
    }

    internal static void UseProgram(uint program)
    {
        var api = Current;
        ((delegate* unmanaged<uint, void>)api.Require(ref api._UseProgram, "glUseProgram"))(program);
    }

    internal static void VertexAttribPointer(uint index, int size, uint type, byte normalized, int stride, nint pointer)
    {
        var api = Current;
        ((delegate* unmanaged<uint, int, uint, byte, int, nint, void>)api.Require(ref api._VertexAttribPointer, "glVertexAttribPointer"))(index, size, type, normalized, stride, pointer);
    }

    internal static void Viewport(int x, int y, int width, int height)
    {
        var api = Current;
        ((delegate* unmanaged<int, int, int, int, void>)api.Require(ref api._Viewport, "glViewport"))(x, y, width, height);
    }
}
