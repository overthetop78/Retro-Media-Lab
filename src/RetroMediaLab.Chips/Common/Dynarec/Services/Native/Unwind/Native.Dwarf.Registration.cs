using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
internal sealed unsafe class DwarfRegistration : IDisposable
{
    private readonly object _gate = new();
    private nint _storage;
    private nint _registeredAddress;
    private readonly bool _darwin;

    internal DwarfRegistration(
        ReadOnlySpan<byte> bytes,
        int fdeOffset)
    {
        if (bytes.IsEmpty || (uint)fdeOffset >= (uint)bytes.Length)
            throw new ArgumentOutOfRangeException(nameof(fdeOffset));

        _darwin = OperatingSystem.IsMacOS();
        if (!_darwin && !OperatingSystem.IsLinux())
            throw new PlatformNotSupportedException();

        nint storage = (nint)NativeMemory.Alloc((nuint)bytes.Length);
        if (storage == 0)
            throw new OutOfMemoryException();

        bool transferred = false;
        try
        {
            bytes.CopyTo(new Span<byte>((void*)storage, bytes.Length));
            nint address = _darwin ? storage + fdeOffset : storage;

            if (_darwin)
                DarwinRegister(address);
            else
                LinuxRegister(address);

            _storage = storage;
            _registeredAddress = address;
            transferred = true;
        }
        finally
        {
            if (!transferred)
                NativeMemory.Free((void*)storage);
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_storage == 0)
                return;

            if (_darwin)
                DarwinDeregister(_registeredAddress);
            else
                LinuxDeregister(_registeredAddress);

            NativeMemory.Free((void*)_storage);
            _storage = 0;
            _registeredAddress = 0;
        }
    }

    [DllImport(MappingConstants.LibGcc, EntryPoint = "__register_frame")]
    private static extern void LinuxRegister(nint address);

    [DllImport(MappingConstants.LibGcc, EntryPoint = "__deregister_frame")]
    private static extern void LinuxDeregister(nint address);

    [DllImport(MappingConstants.DarwinLibrary, EntryPoint = "__register_frame")]
    private static extern void DarwinRegister(nint address);

    [DllImport(MappingConstants.DarwinLibrary, EntryPoint = "__deregister_frame")]
    private static extern void DarwinDeregister(nint address);
}
}
