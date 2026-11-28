using System.Runtime.CompilerServices;
using SharpGen.Runtime;
using Vortice;
using Vortice.Direct3D9;

namespace RetroMediaLab.Chips.Video.NEC.PowerVr2.Direct3D9;

internal static class PvrDx9ResourceCalls
{
    internal static void StretchRect(this IDirect3DDevice9 device, IDirect3DSurface9 source, RawRect? sourceRect,
        IDirect3DSurface9 destination, RawRect? destinationRect, TextureFilter filter)
    {
        device.StretchRect(source, ToRect(source, sourceRect), destination, ToRect(destination, destinationRect), filter);
    }

    private static Rect ToRect(IDirect3DSurface9 surface, RawRect? rect)
    {
        if (rect is { } bounds)
            return new Rect(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);

        SurfaceDescription description = surface.Description;
        return new Rect(0, 0, (int)description.Width, (int)description.Height);
    }

    private static Result TryCall<T>(Func<T> call, out T result)
    {
        try
        {
            result = call();
            return Result.Ok;
        }
        catch (SharpGenException failure)
        {
            result = default!;
            return failure.ResultCode;
        }
    }

    internal static Result CreateDevice(this IDirect3D9 runtime, uint adapter, DeviceType type, nint window,
        CreateFlags flags, PresentParameters parameters, out IDirect3DDevice9? device) =>
        TryCall(() => runtime.CreateDevice(adapter, type, window, flags, parameters), out device);

    internal static Result ResetDevice(this IDirect3DDevice9 device, ref PresentParameters parameters)
    {
        try
        {
            device.Reset(ref parameters);
            return Result.Ok;
        }
        catch (SharpGenException failure)
        {
            return failure.ResultCode;
        }
    }

    internal static Result CreateVertexBuffer(this IDirect3DDevice9 device, uint size, Usage usage, VertexFormat format,
        Pool pool, out IDirect3DVertexBuffer9? buffer) =>
        TryCall(() => device.CreateVertexBuffer(size, usage, format, pool), out buffer);

    internal static Result CreateIndexBuffer(this IDirect3DDevice9 device, uint size, Usage usage, bool index16,
        Pool pool, out IDirect3DIndexBuffer9? buffer) =>
        TryCall(() => device.CreateIndexBuffer(size, usage, index16, pool), out buffer);

    internal static Result CreateDepthStencilSurface(this IDirect3DDevice9 device, uint width, uint height, Format format,
        MultisampleType sampleType, int quality, bool discard, out IDirect3DSurface9? surface) =>
        TryCall(() => device.CreateDepthStencilSurface(width, height, format, sampleType, quality, discard), out surface);

    internal static Result CreateVertexDeclaration(this IDirect3DDevice9 device, VertexElement[] elements,
        out IDirect3DVertexDeclaration9? vertexDeclaration) =>
        TryCall(() => device.CreateVertexDeclaration(elements), out vertexDeclaration);

    internal static Result CreateTexture(this IDirect3DDevice9 device, uint width, uint height, uint levels,
        Usage usage, Format format, Pool pool, out IDirect3DTexture9? texture) =>
        TryCall(() => device.CreateTexture(width, height, levels, usage, format, pool), out texture);

    internal static Result CreateOffscreenPlainSurface(this IDirect3DDevice9 device, uint width, uint height,
        Format format, Pool pool, out IDirect3DSurface9? surface) =>
        TryCall(() => device.CreateOffscreenPlainSurface(width, height, format, pool), out surface);

    internal static Result GetRenderTarget(this IDirect3DDevice9 device, int index, out IDirect3DSurface9? surface) =>
        TryCall(() => device.GetRenderTarget(index), out surface);

    internal static Result GetSurfaceLevel(this IDirect3DTexture9 texture, uint level, out IDirect3DSurface9? surface) =>
        TryCall(() => texture.GetSurfaceLevel(level), out surface);

    internal static Result GetLevelDesc(this IDirect3DTexture9 texture, uint level, out SurfaceDescription description) =>
        TryCall(() => texture.GetLevelDesc(level), out description);

    internal static Result LockRect(this IDirect3DTexture9 texture, uint level, out LockedRectangle locked, LockFlags flags) =>
        TryCall(() => texture.LockRect(level, flags), out locked);

    internal static Result Lock(this IDirect3DVertexBuffer9 buffer, uint offset, uint size, out nint pointer, LockFlags flags) =>
        TryCall(() => buffer.LockToPointer(offset, size, flags), out pointer);

    internal static Result Lock(this IDirect3DIndexBuffer9 buffer, uint offset, uint size, out nint pointer, LockFlags flags) =>
        TryCall(() => buffer.LockToPointer(offset, size, flags), out pointer);

    internal static Rect ToDeviceRect(RawRect rect) => new(rect.Left, rect.Top, rect.Right, rect.Bottom);

    internal static Result LockRect(this IDirect3DSurface9 surface, out LockedRectangle locked, RawRect rectangle, LockFlags flags) =>
        TryCall(() => surface.LockRect(ToDeviceRect(rectangle), flags), out locked);

    internal static Result TryInvoke(Action invoke)
    {
        try
        {
            invoke();
            return Result.Ok;
        }
        catch (SharpGenException failure)
        {
            return failure.ResultCode;
        }
    }

    internal static Result Unlock(this IDirect3DSurface9 surface) => TryInvoke(surface.UnlockRect);

    internal static Result SetViewport(this IDirect3DDevice9 device, Viewport viewport) =>
        TryInvoke(() => device.Viewport = viewport);

    internal static void SetScissorRect(this IDirect3DDevice9 device, in RawRect rect) =>
        device.ScissorRect = ToDeviceRect(rect);

    internal static Result SetVertexShader(this IDirect3DDevice9 device, IDirect3DVertexShader9? shader) =>
        TryInvoke(() => device.VertexShader = shader);

    internal static Result SetPixelShader(this IDirect3DDevice9 device, IDirect3DPixelShader9? shader) =>
        TryInvoke(() => device.PixelShader = shader);

    internal static unsafe void SetPixelShaderConstantF(this IDirect3DDevice9 device, uint register, float* values, uint count) =>
        SetPixelShaderConstantNative(device, register, (nint)values, count);

    internal static unsafe Result SetVertexShaderConstantF(this IDirect3DDevice9 device, uint register, float* values, uint count)
    {
        try
        {
            SetVertexShaderConstantNative(device, register, (nint)values, count);
            return Result.Ok;
        }
        catch (SharpGenException failure)
        {
            return failure.ResultCode;
        }
    }

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "SetPixelShaderConstantF")]
    private static extern void SetPixelShaderConstantNative(IDirect3DDevice9 device, uint register, nint values, uint count);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "SetVertexShaderConstantF")]
    private static extern void SetVertexShaderConstantNative(IDirect3DDevice9 device, uint register, nint values, uint count);
}
