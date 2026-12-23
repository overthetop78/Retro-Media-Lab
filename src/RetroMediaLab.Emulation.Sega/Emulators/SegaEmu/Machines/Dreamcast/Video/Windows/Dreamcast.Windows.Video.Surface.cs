using System.ComponentModel;
using System.Runtime.InteropServices;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastWindowsVideoSurface : IDisposable
{
    private const uint PopupWindow = 0x80000000;
    private const uint DrawToWindowAndSupportOpenGl = 0x24;
    private const uint DoubleBuffer = 0x01;
    private nint _deviceContext;
    private nint _renderingContext;
    private nint _openGlLibrary;

    internal nint Window { get; private set; }
    internal nint OpenGlContext => _renderingContext;
    internal int OpenGlPixelFormat { get; private set; }

    internal unsafe DreamcastWindowsVideoSurface(int width, int height, bool openGl)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException();

        bool ready = false;
        try
        {
            Window = CreateWindowExW(0, "STATIC", "", PopupWindow, 0, 0, width, height, 0, 0, 0, 0);
            if (Window == 0)
                throw new Win32Exception(Marshal.GetLastWin32Error());
            if (openGl)
            {
                _deviceContext = GetDC(Window);
                if (_deviceContext == 0)
                    throw new Win32Exception(ErrorMessages.DreamcastVideoDeviceContextFailed());

                byte* descriptor = stackalloc byte[40];
                new Span<byte>(descriptor, 40).Clear();
                *(ushort*)descriptor = 40;
                *(ushort*)(descriptor + 2) = 1;
                *(uint*)(descriptor + 4) = DrawToWindowAndSupportOpenGl | DoubleBuffer;
                descriptor[9] = 32;
                int pixelFormat = ChoosePixelFormat(_deviceContext, descriptor);
                if (pixelFormat == 0 || !SetPixelFormat(_deviceContext, pixelFormat, descriptor))
                    throw new Win32Exception(ErrorMessages.DreamcastVideoPixelFormatFailed());

                OpenGlPixelFormat = pixelFormat;
                _renderingContext = WglCreateContext(_deviceContext);
                if (_renderingContext == 0 || !WglMakeCurrent(_deviceContext, _renderingContext))
                    throw new Win32Exception(ErrorMessages.DreamcastVideoContextFailed());
                _openGlLibrary = NativeLibrary.Load("opengl32.dll");
            }
            ready = true;
        }
        finally
        {
            if (!ready)
                Dispose();
        }
    }

    internal nint GetOpenGlProcAddress(string name)
    {
        nint address = WglGetProcAddress(name);
        if (address is 0 or 1 or 2 or 3 or -1)
            NativeLibrary.TryGetExport(_openGlLibrary, name, out address);
        return address;
    }

    public void Dispose()
    {
        try
        {
            if (_renderingContext != 0)
            {
                WglMakeCurrent(0, 0);
                WglDeleteContext(_renderingContext);
                _renderingContext = 0;
            }
        }
        finally
        {
            try
            {
                if (_openGlLibrary != 0)
                {
                    NativeLibrary.Free(_openGlLibrary);
                    _openGlLibrary = 0;
                }
            }
            finally
            {
                try
                {
                    if (_deviceContext != 0)
                    {
                        ReleaseDC(Window, _deviceContext);
                        _deviceContext = 0;
                    }
                }
                finally
                {
                    if (Window != 0)
                    {
                        DestroyWindow(Window);
                        Window = 0;
                    }
                }
            }
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true, ExactSpelling = true)]
    private static extern nint CreateWindowExW(uint styleEx, string className, string title, uint style,
        int x, int y, int width, int height, nint parent, nint menu, nint instance, nint parameter);
    [DllImport("user32.dll")] private static extern bool DestroyWindow(nint window);
    [DllImport("user32.dll")] private static extern nint GetDC(nint window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(nint window, nint deviceContext);
    [DllImport("gdi32.dll")] private static extern unsafe int ChoosePixelFormat(nint deviceContext, byte* descriptor);
    [DllImport("gdi32.dll")] private static extern unsafe bool SetPixelFormat(nint deviceContext, int format, byte* descriptor);
    [DllImport("opengl32.dll", EntryPoint = "wglCreateContext")] private static extern nint WglCreateContext(nint deviceContext);
    [DllImport("opengl32.dll", EntryPoint = "wglDeleteContext")] private static extern bool WglDeleteContext(nint context);
    [DllImport("opengl32.dll", EntryPoint = "wglMakeCurrent")] private static extern bool WglMakeCurrent(nint deviceContext, nint context);
    [DllImport("opengl32.dll", EntryPoint = "wglGetProcAddress", CharSet = CharSet.Ansi, ExactSpelling = true)]
    private static extern nint WglGetProcAddress(string name);
}
