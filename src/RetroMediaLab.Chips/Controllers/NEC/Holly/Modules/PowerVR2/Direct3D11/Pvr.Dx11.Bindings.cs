using System.Runtime.CompilerServices;
using Vortice.Direct3D11;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Direct3D11;

internal static unsafe class PvrDx11Bindings
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void BindRenderTarget(this ID3D11DeviceContext context,
        ID3D11RenderTargetView? target, ID3D11DepthStencilView? depth)
    {
        nint pointer = target?.NativePointer ?? 0;
        SetRenderTargets(context, 1, &pointer, depth);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void BindPixelResource(this ID3D11DeviceContext context,
        uint slot, ID3D11ShaderResourceView? view)
    {
        nint pointer = view?.NativePointer ?? 0;
        SetPixelResources(context, slot, 1, &pointer);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void BindVertexBuffer(this ID3D11DeviceContext context,
        uint slot, ID3D11Buffer? buffer, uint stride, uint offset)
    {
        nint pointer = buffer?.NativePointer ?? 0;
        SetVertexBuffers(context, slot, 1, &pointer, &stride, &offset);
    }

    // Vortice 3.8.3 exposes these native pointer overloads internally.
    // Direct3D allows null handles when unbinding; no fictitious COM object is needed.
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "OMSetRenderTargets")]
    internal static extern void SetRenderTargets(ID3D11DeviceContext context, uint count, void* views, ID3D11DepthStencilView? depth);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "IASetVertexBuffers")]
    internal static extern void SetVertexBuffers(ID3D11DeviceContext context, uint slot, uint count, void* buffers, void* strides, void* offsets);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "OMSetRenderTargetsAndUnorderedAccessViews")]
    internal static extern void SetTargetsAndAccessViews(ID3D11DeviceContext context, uint count, void* targets, nint depth, uint firstAccessView, uint accessViewCount, void* accessViews, void* counters);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "PSSetConstantBuffers")]
    internal static extern void SetPixelBuffers(ID3D11DeviceContext context, uint slot, uint count, void* buffers);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "PSSetSamplers")]
    internal static extern void SetPixelSamplers(ID3D11DeviceContext context, uint slot, uint count, void* samplers);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "CSSetShaderResources")]
    internal static extern void SetComputeResources(ID3D11DeviceContext context, uint slot, uint count, void* views);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "DSSetShaderResources")]
    internal static extern void SetDomainResources(ID3D11DeviceContext context, uint slot, uint count, void* views);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "GSSetShaderResources")]
    internal static extern void SetGeometryResources(ID3D11DeviceContext context, uint slot, uint count, void* views);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "HSSetShaderResources")]
    internal static extern void SetHullResources(ID3D11DeviceContext context, uint slot, uint count, void* views);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "PSSetShaderResources")]
    internal static extern void SetPixelResources(ID3D11DeviceContext context, uint slot, uint count, void* views);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "VSSetShaderResources")]
    internal static extern void SetVertexResources(ID3D11DeviceContext context, uint slot, uint count, void* views);

}
