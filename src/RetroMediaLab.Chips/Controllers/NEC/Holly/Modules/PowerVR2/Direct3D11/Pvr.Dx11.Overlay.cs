using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using Vortice.Direct3D11;
using RawRect = Vortice.RawRect;
using Vortice.Direct3D;
using Vortice.DXGI;
using Vortice.Mathematics;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Direct3D11;

internal sealed unsafe partial class PvrDx11Overlay
{
    internal void Draw(int width, int height, bool crosshair)
    {
        _deviceContext.RSSetScissorRect(new RawRect(0, 0, width, height));
        if (crosshair)
        {
            float* colors = stackalloc float[4];
            for (int i = 0; i < _context.Module.CrosshairColor.Length; i++)
            {
                if (!PvrOsd.CrosshairNeeded(_context.Module, i))
                    continue;
                if (_xhairTexture == null)
                {
                    ReadOnlySpan<uint> texData = PvrOsd.GetCrosshairTextureData();
                    Texture2DDescription desc = default;
                    desc.Width = 16;
                    desc.Height = 16;
                    desc.ArraySize = 1;
                    desc.SampleDescription.Count = 1;
                    desc.Usage = ResourceUsage.Default;
                    desc.BindFlags = BindFlags.ShaderResource;
                    desc.Format = Format.R8G8B8A8_UNorm;
                    desc.MipLevels = 1;

                    if (_device.CreateTexture2D(desc, out _xhairTexture).Success)
                    {
                        ShaderResourceViewDescription viewDesc = default;
                        viewDesc.Format = desc.Format;
                        viewDesc.ViewDimension = ShaderResourceViewDimension.Texture2D;
                        viewDesc.Texture2D.MipLevels = desc.MipLevels;
                        _device.CreateShaderResourceView(_xhairTexture, viewDesc, out _xhairTextureView);

                        fixed (uint* source = texData)
                            _deviceContext.UpdateSubresource(_xhairTexture, 0, null, (nint)source, 16 * 4, 16 * 4 * 16);
                    }
                }

                (float x, float y) = PvrOsd.GetCrosshairPosition(_context.Module, _context.DisplaySettings, i);
                float halfWidth = _context.Module.CrosshairSize * _context.DisplaySettings.UiScale / 2f;
                float halfHeight = halfWidth;
                _deviceContext.RSSetViewport(new Viewport(x - halfWidth, y - halfHeight, halfWidth * 2, halfHeight * 2, 0f, 1f));

                uint color = _context.Module.CrosshairColor[i];
                colors[0] = (color & 0xff) / 255f;
                colors[1] = ((color >> 8) & 0xff) / 255f;
                colors[2] = ((color >> 16) & 0xff) / 255f;
                colors[3] = ((color >> 24) & 0xff) / 255f;
                _deviceContext.OMSetBlendState(_blendStates.GetState(true, 4, 5, false, false), null, uint.MaxValue);
                _quad.Draw(_xhairTextureView, _samplers.GetSampler(false), colors);
            }
        }
    }
}
