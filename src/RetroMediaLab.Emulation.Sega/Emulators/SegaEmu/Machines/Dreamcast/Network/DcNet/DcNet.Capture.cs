using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Network.DcNet;

internal sealed partial class DcNetService
{
    private sealed class WiresharkCapture : IDisposable
    {
#if WIRESHARK_DUMP
        private readonly object _gate = new();
        private BinaryWriter? _writer;
        private long _lastPppTimestamp;
#endif

        [Conditional(CaptureCompilationSymbol)]
        internal void Ppp(ReadOnlySpan<byte> data, bool egress)
        {
#if WIRESHARK_DUMP
            if (data.IsEmpty)
                return;
            lock (_gate)
            {
                try
                {
                    long now = Environment.TickCount64;
                    if (_writer is null)
                    {
                        _writer = new BinaryWriter(File.Open(PppCaptureFileName, FileMode.Append, FileAccess.Write, FileShare.Read));
                        _writer.Write((byte)7);
                        _writer.Write(BinaryPrimitives.ReverseEndianness((uint)DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
                        _lastPppTimestamp = now;
                    }
                    uint delta = unchecked((uint)(now / 100 - _lastPppTimestamp / 100));
                    if (delta < 256)
                    {
                        _writer.Write((byte)6);
                        _writer.Write((byte)delta);
                    }
                    else
                    {
                        _writer.Write((byte)5);
                        _writer.Write(BinaryPrimitives.ReverseEndianness(delta));
                    }
                    _lastPppTimestamp = now;
                    _writer.Write(egress ? (byte)1 : (byte)2);
                    _writer.Write(BinaryPrimitives.ReverseEndianness((ushort)data.Length));
                    _writer.Write(data);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    Debug.WriteLine(exception.Message);
                }
            }
#endif
        }

        [Conditional(CaptureCompilationSymbol)]
        internal void Ethernet(ReadOnlySpan<byte> frame)
        {
#if WIRESHARK_DUMP
            lock (_gate)
            {
                try
                {
                    if (_writer is null)
                    {
                        _writer = OpenEthernetCapture();
                        _writer.Write(0x0a0d0d0a);
                        _writer.Write(28);
                        _writer.Write(0x1a2b3c4d);
                        _writer.Write(1);
                        _writer.Write(ulong.MaxValue);
                        _writer.Write(28);
                        _writer.Write(1);
                        _writer.Write(20);
                        _writer.Write(1);
                        _writer.Write(0);
                        _writer.Write(20);
                    }
                    int padding = (4 - frame.Length % 4) % 4;
                    int blockSize = frame.Length + padding + 32;
                    ulong microseconds = (ulong)Environment.TickCount64 * 1000;
                    _writer.Write(6);
                    _writer.Write(blockSize);
                    _writer.Write(0);
                    _writer.Write((uint)(microseconds >> 32));
                    _writer.Write((uint)microseconds);
                    _writer.Write(frame.Length);
                    _writer.Write(frame.Length);
                    _writer.Write(frame);
                    for (int i = 0; i < padding; i++)
                        _writer.Write((byte)0);
                    _writer.Write(blockSize);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    Debug.WriteLine(exception.Message);
                }
            }
#endif
        }

#if WIRESHARK_DUMP
        private static BinaryWriter OpenEthernetCapture()
        {
            try
            {
                return new BinaryWriter(File.Create(EthernetCaptureFileName));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                string? home = Environment.GetEnvironmentVariable(HomeEnvironmentVariable);
                if (string.IsNullOrEmpty(home))
                    throw;
                return new BinaryWriter(File.Create(Path.Combine(home, EthernetCaptureFileName)));
            }
        }
#endif

        public void Dispose()
        {
#if WIRESHARK_DUMP
            lock (_gate)
            {
                _writer?.Dispose();
                _writer = null;
            }
#endif
        }
    }
}
