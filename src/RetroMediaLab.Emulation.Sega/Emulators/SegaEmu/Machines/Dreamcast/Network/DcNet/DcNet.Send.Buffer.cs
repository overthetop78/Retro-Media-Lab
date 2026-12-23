using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Network.DcNet;

internal sealed partial class DcNetService
{
    private sealed class SendBuffer(bool ethernet, WiresharkCapture capture) : IDisposable
    {
        private readonly object _gate = new();
        private readonly SemaphoreSlim _ready = new(0, 1);
        private readonly byte[] _buffer = new byte[ethernet ? EthernetSendBufferSize : MaxPppFrameSize];
        private int _pending;
        private bool _disposed;

        internal void Post(ReadOnlySpan<byte> data)
        {
            lock (_gate)
            {
                if (_disposed)
                    return;

                int prefix = ethernet ? sizeof(ushort) : 0;
                int available = _buffer.Length - _pending;
                if (data.Length > available - prefix)
                {
                    Trace.TraceWarning(ethernet ? DreamcastNetworkDiagnostics.EthernetBufferFull : DreamcastNetworkDiagnostics.PppBufferFull);
                    return;
                }

                bool wasEmpty = _pending == 0;
                if (ethernet)
                {
                    if (data.Length >= MinimumCapturedEthernetFrameSize)
                        capture.Ethernet(data);
                    BinaryPrimitives.WriteUInt16LittleEndian(_buffer.AsSpan(_pending), (ushort)data.Length);
                    _pending += prefix;
                }
                data.CopyTo(_buffer.AsSpan(_pending));
                _pending += data.Length;
                if (wasEmpty && _pending != 0)
                    _ready.Release();
            }
        }

        internal async Task SendAsync(NetworkStream stream, CancellationToken cancellation)
        {
            while (true)
            {
                await _ready.WaitAsync(cancellation).ConfigureAwait(false);
                bool hasPending;
                do
                {
                    int size;
                    lock (_gate)
                    {
                        size = _pending;
                        if (!ethernet)
                            capture.Ppp(_buffer.AsSpan(0, size), true);
                    }
                    await stream.WriteAsync(_buffer.AsMemory(0, size), cancellation).ConfigureAwait(false);
                    lock (_gate)
                    {
                        _pending -= size;
                        hasPending = _pending != 0;
                        if (hasPending)
                            _buffer.AsSpan(size, _pending).CopyTo(_buffer);
                    }
                }
                while (hasPending);
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                if (_disposed)
                    return;
                _disposed = true;
                _ready.Dispose();
            }
        }
    }

}
