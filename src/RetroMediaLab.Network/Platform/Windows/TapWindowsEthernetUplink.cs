using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;
using RetroMediaLab.Network.Interfaces;

namespace RetroMediaLab.Network.Platform.Windows;

[SupportedOSPlatform("windows")]
public sealed class TapWindowsEthernetUplink : IEthernetUplink
{
    private const uint ReadWriteAccess = 0xc0000000;
    private const uint OpenExisting = 3;
    private const uint OverlappedIo = 0x40000000;
    private const uint SetMediaStatus = (0x22u << 16) | (6u << 2);
    private const int IoPending = 997;
    private readonly FileStream _device;

    public TapWindowsEthernetUplink(Guid adapterId)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException();
        if (adapterId == Guid.Empty)
            throw new ArgumentException("A TAP-Windows6 adapter identifier is required.", nameof(adapterId));

        SafeFileHandle handle = CreateFile($@"\\.\Global\{adapterId:B}.tap", ReadWriteAccess, 0, 0, OpenExisting, OverlappedIo, 0);
        bool transferred = false;
        try
        {
            if (handle.IsInvalid)
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            ConnectMedia(handle);
            _device = new FileStream(handle, FileAccess.ReadWrite, bufferSize: 1, isAsync: true);
            transferred = true;
        }
        finally
        {
            if (!transferred)
                handle.Dispose();
        }
    }

    public ValueTask<int> ReceiveAsync(Memory<byte> destination, CancellationToken cancellationToken = default) =>
        _device.ReadAsync(destination, cancellationToken);

    public ValueTask SendAsync(ReadOnlyMemory<byte> frame, CancellationToken cancellationToken = default) =>
        _device.WriteAsync(frame, cancellationToken);

    public ValueTask DisposeAsync() => _device.DisposeAsync();

    private static unsafe void ConnectMedia(SafeFileHandle handle)
    {
        using var complete = new EventWaitHandle(false, EventResetMode.ManualReset);
        var operation = new NativeOverlapped { EventHandle = complete.SafeWaitHandle.DangerousGetHandle() };
        uint connected = 1;
        if (DeviceIoControl(handle, SetMediaStatus, &connected, sizeof(uint), &connected, sizeof(uint), out _, &operation))
            return;
        int error = Marshal.GetLastPInvokeError();
        if (error != IoPending)
            throw new Win32Exception(error);
        if (!GetOverlappedResult(handle, &operation, out _, true))
            throw new Win32Exception(Marshal.GetLastPInvokeError());
    }

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string path, uint access, uint share, nint security, uint mode, uint flags, nint template);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern unsafe bool DeviceIoControl(SafeFileHandle device, uint code, void* input, uint inputSize,
        void* output, uint outputSize, out uint returned, NativeOverlapped* operation);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern unsafe bool GetOverlappedResult(SafeFileHandle device, NativeOverlapped* operation, out uint transferred,
        [MarshalAs(UnmanagedType.Bool)] bool wait);
}
