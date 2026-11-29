using System;
using System.Runtime.InteropServices;
using Vortice.Direct3D9;

namespace RetroMediaLab.Chips.Video.NEC.PowerVr2.Direct3D9;

internal sealed unsafe partial class PvrDx9Overlay
{
    internal void Init(IDirect3DDevice9 device)
    {
        device.AddRef();
        _device = new IDirect3DDevice9(device.NativePointer);
    }

    internal void Term()
    {
        try
        {
            _device?.Dispose();
            _device = null;
        }
        finally
        {
            try
            {
                _xhairTexture?.Dispose();
                _xhairTexture = null;
            }
            finally
            {
            }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Vertex(float X, float Y, float Z, float U, float V);

    private IDirect3DDevice9? _device;
    private IDirect3DTexture9? _xhairTexture;
}
