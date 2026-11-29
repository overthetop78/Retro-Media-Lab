using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using Microsoft.Win32.SafeHandles;
using RetroMediaLab.Network.Interfaces;

namespace RetroMediaLab.Network.Platform.Linux;

[SupportedOSPlatform("linux")]
public sealed class TapLinuxEthernetUplink : IEthernetUplink
{
    private const int NonBlocking = 0x800;
    private const int CloseOnExec = 0x80000;
    private const int Interrupted = 4;
    private const int WouldBlock = 11;
    private const short Readable = 1;
    private const short Writable = 4;
    private readonly SafeFileHandle _device;

    public unsafe TapLinuxEthernetUplink(string interfaceName)
    {
        if (!OperatingSystem.IsLinux() || RuntimeInformation.ProcessArchitecture is not
            (Architecture.X64 or Architecture.X86 or Architecture.Arm64))
            throw new PlatformNotSupportedException();
        ArgumentException.ThrowIfNullOrWhiteSpace(interfaceName);
        byte[] name = Encoding.UTF8.GetBytes(interfaceName);
        if (name.Length >= 16 || name.AsSpan().Contains((byte)0))
            throw new ArgumentException("Invalid Linux TAP interface name.", nameof(interfaceName));

        int fd = Open("/dev/net/tun", 2 | NonBlocking | CloseOnExec);
        if (fd < 0)
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        var device = new SafeFileHandle(fd, ownsHandle: true);
        bool attached = false;
        try
        {
            Span<byte> request = stackalloc byte[40];
            request.Clear();
            name.CopyTo(request);
            short flags = 0x1002; // IFF_TAP | IFF_NO_PI
            MemoryMarshal.Write(request[16..], in flags);
            fixed (byte* pointer = request)
                if (Ioctl(device, 0x400454ca, pointer) < 0) // TUNSETIFF
                    throw new Win32Exception(Marshal.GetLastPInvokeError());
            _device = device;
            attached = true;
        }
        finally
        {
            if (!attached)
                device.Dispose();
        }
    }

    public ValueTask<int> ReceiveAsync(Memory<byte> destination, CancellationToken cancellationToken = default) =>
        new(Task.Run(() => Transfer(destination, Readable, cancellationToken), cancellationToken));

    public async ValueTask SendAsync(ReadOnlyMemory<byte> frame, CancellationToken cancellationToken = default)
    {
        int written = await Task.Run(() => Transfer(frame, Writable, cancellationToken), cancellationToken).ConfigureAwait(false);
        if (written != frame.Length)
            throw new IOException("The TAP interface did not accept the complete Ethernet frame.");
    }

    private unsafe int Transfer(ReadOnlyMemory<byte> buffer, short direction, CancellationToken token)
    {
        using var pin = buffer.Pin();
        while (true)
        {
            token.ThrowIfCancellationRequested();
            nint count = direction == Readable
                ? Read(_device, pin.Pointer, (nuint)buffer.Length)
                : Write(_device, pin.Pointer, (nuint)buffer.Length);
            if (count >= 0)
                return (int)count;
            int error = Marshal.GetLastPInvokeError();
            if (error == WouldBlock)
                Wait(direction, token);
            else if (error != Interrupted)
                throw new Win32Exception(error);
        }
    }

    private unsafe void Wait(short direction, CancellationToken token)
    {
        int wakeFd = EventFd(0, NonBlocking | CloseOnExec);
        if (wakeFd < 0)
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        using var wake = new SafeFileHandle(wakeFd, ownsHandle: true);
        using var registration = token.UnsafeRegister(static state => Signal((SafeFileHandle)state!), wake);

        bool referenced = false;
        try
        {
            _device.DangerousAddRef(ref referenced);
            PollDescriptor* descriptors = stackalloc PollDescriptor[2];
            descriptors[0] = new((int)_device.DangerousGetHandle(), direction);
            descriptors[1] = new(wakeFd, Readable);
            while (Poll(descriptors, 2, -1) < 0)
            {
                int error = Marshal.GetLastPInvokeError();
                if (error != Interrupted)
                    throw new Win32Exception(error);
                token.ThrowIfCancellationRequested();
            }
            token.ThrowIfCancellationRequested();
            if ((descriptors[0].Result & direction) == 0)
                throw new IOException("The TAP interface is unavailable.");
        }
        finally
        {
            if (referenced)
                _device.DangerousRelease();
        }
    }

    private static unsafe void Signal(SafeFileHandle wake)
    {
        ulong signal = 1;
        while (Write(wake, &signal, sizeof(ulong)) < 0 && Marshal.GetLastPInvokeError() == Interrupted)
        {
        }
    }

    public ValueTask DisposeAsync()
    {
        _device.Dispose();
        return ValueTask.CompletedTask;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PollDescriptor(int fd, short events)
    {
        public int Fd = fd;
        public short Events = events;
        public short Result = 0;
    }

    [DllImport("libc", EntryPoint = "open", SetLastError = true)]
    private static extern int Open([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags);
    [DllImport("libc", EntryPoint = "ioctl", SetLastError = true)]
    private static extern unsafe int Ioctl(SafeFileHandle fd, nuint request, void* argument);
    [DllImport("libc", EntryPoint = "eventfd", SetLastError = true)]
    private static extern int EventFd(uint value, int flags);
    [DllImport("libc", EntryPoint = "poll", SetLastError = true)]
    private static extern unsafe int Poll(PollDescriptor* descriptors, nuint count, int timeout);
    [DllImport("libc", EntryPoint = "read", SetLastError = true)]
    private static extern unsafe nint Read(SafeFileHandle fd, void* buffer, nuint count);
    [DllImport("libc", EntryPoint = "write", SetLastError = true)]
    private static extern unsafe nint Write(SafeFileHandle fd, void* buffer, nuint count);
}
