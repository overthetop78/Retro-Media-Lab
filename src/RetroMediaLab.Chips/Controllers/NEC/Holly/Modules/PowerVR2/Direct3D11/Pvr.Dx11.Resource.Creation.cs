using SharpGen.Runtime;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Direct3D11;

internal static class PvrDx11ResourceCreation
{
    private static Result TryCreate<T>(Func<T> create, out T? resource) where T : class
    {
        try
        {
            resource = create();
            return Result.Ok;
        }
        catch (SharpGenException failure)
        {
            resource = null;
            return failure.ResultCode;
        }
    }

    internal static Result CreateTexture2D(this ID3D11Device device, Texture2DDescription description,
        out ID3D11Texture2D? texture) =>
        TryCreate(() => device.CreateTexture2D(description), out texture);

    internal static Result CreateTexture2D(this ID3D11Device device, Texture2DDescription description, SubresourceData data,
        out ID3D11Texture2D? texture) =>
        TryCreate(() => device.CreateTexture2D(description, data), out texture);

    internal static Result CreateShaderResourceView(this ID3D11Device device, ID3D11Resource? resource, ShaderResourceViewDescription? description,
        out ID3D11ShaderResourceView? view) =>
        TryCreate(() => device.CreateShaderResourceView(resource!, description), out view);

    internal static Result CreateUnorderedAccessView(this ID3D11Device device, ID3D11Resource? resource, UnorderedAccessViewDescription? description,
        out ID3D11UnorderedAccessView? view) =>
        TryCreate(() => device.CreateUnorderedAccessView(resource!, description), out view);

    internal static Result CreateRenderTargetView(this ID3D11Device device, ID3D11Resource? resource, RenderTargetViewDescription? description,
        out ID3D11RenderTargetView? view) =>
        TryCreate(() => device.CreateRenderTargetView(resource!, description), out view);

    internal static Result CreateDepthStencilView(this ID3D11Device device, ID3D11Resource? resource, DepthStencilViewDescription? description,
        out ID3D11DepthStencilView? view) =>
        TryCreate(() => device.CreateDepthStencilView(resource!, description), out view);

    internal static Result CreateSamplerState(this ID3D11Device device, SamplerDescription description,
        out ID3D11SamplerState? state) =>
        TryCreate(() => device.CreateSamplerState(description), out state);

    internal static Result CreateRasterizerState(this ID3D11Device device, RasterizerDescription description,
        out ID3D11RasterizerState? state) =>
        TryCreate(() => device.CreateRasterizerState(description), out state);

    internal static Result CreateDepthStencilState(this ID3D11Device device, DepthStencilDescription description,
        out ID3D11DepthStencilState? state) =>
        TryCreate(() => device.CreateDepthStencilState(description), out state);

    internal static Result CreateBlendState(this ID3D11Device device, BlendDescription description,
        out ID3D11BlendState? state) =>
        TryCreate(() => device.CreateBlendState(description), out state);

    internal static Result CreateInputLayout(this ID3D11Device device, InputElementDescription[] elements, Blob blob,
        out ID3D11InputLayout? layout) =>
        TryCreate(() => device.CreateInputLayout(elements, blob), out layout);

    internal static Result CreateVertexShader(this ID3D11Device device, Blob blob,
        out ID3D11VertexShader? shader) =>
        TryCreate(() => device.CreateVertexShader(blob), out shader);

    internal static Result CreatePixelShader(this ID3D11Device device, Blob blob,
        out ID3D11PixelShader? shader) =>
        TryCreate(() => device.CreatePixelShader(blob), out shader);

    internal static Result CreateSwapChainForHwnd(this IDXGIFactory2 factory, ID3D11Device device, nint window,
        SwapChainDescription1 description, out IDXGISwapChain1? swapChain) =>
        TryCreate(() => factory.CreateSwapChainForHwnd(device, window, description, null, null), out swapChain);

    internal static Result CreateSwapChain(this IDXGIFactory1 factory, ID3D11Device device,
        SwapChainDescription description, out IDXGISwapChain? swapChain) =>
        TryCreate(() => factory.CreateSwapChain(device, description), out swapChain);
}
