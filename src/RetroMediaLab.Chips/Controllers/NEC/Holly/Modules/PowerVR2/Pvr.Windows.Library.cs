using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal sealed class PvrWindowsLibrary(string? name = null) : IDisposable
{
    private nint _handle;

    internal bool Loaded => _handle != 0;

    internal bool Load(string? libraryName)
    {
        Dispose();
        return libraryName is not null && NativeLibrary.TryLoad(libraryName, out _handle);
    }

    internal T? GetFunction<T>(string functionName) where T : Delegate
    {
        if (!Loaded && !Load(name))
            return null;

        return NativeLibrary.TryGetExport(_handle, functionName, out nint address)
            ? Marshal.GetDelegateForFunctionPointer<T>(address)
            : null;
    }

    public void Dispose()
    {
        if (_handle == 0)
            return;

        try
        {
            NativeLibrary.Free(_handle);
        }
        finally
        {
            _handle = 0;
        }
    }
}
