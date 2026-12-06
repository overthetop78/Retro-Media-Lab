using System.Buffers.Binary;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Constants;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private readonly Queue<byte> _txBytes = new();
    private readonly bool _transmitConnected;
    private readonly int _transmitBufferLimit;
    // Host resource protection only: this is not an emulated hardware FIFO capacity.
    public bool HostTransmitOverflowed { get; private set; }
    private byte _txByte;
    private byte _txCycle;

    public int UartBaudRate => Yx5200UartConstants.BaudRate;

    /// <summary>Returns the next TX level; the owner calls once per UART bit period.</summary>
    public bool ClockTransmitBit()
    {
        if (_txCycle == 0)
        {
            if (!_txBytes.TryDequeue(out _txByte))
                return true;
            _txCycle = 1;
            return false;
        }
        if (_txCycle <= 8)
            return (_txByte & (1 << (_txCycle++ - 1))) != 0;
        _txCycle = 0;
        return true;
    }

    private void QueueResponse(byte command, ushort parameter)
    {
        if (!_transmitConnected) return;
        if (_txBytes.Count > _transmitBufferLimit - Yx5200UartConstants.FrameLength)
        {
            HostTransmitOverflowed = true;
            return;
        }
        Span<byte> frame = stackalloc byte[Yx5200UartConstants.FrameLength];
        frame[0] = Yx5200UartConstants.StartMarker;
        frame[1] = Yx5200UartConstants.Version;
        frame[2] = Yx5200UartConstants.PayloadLength;
        frame[3] = command;
        frame[4] = 0;
        BinaryPrimitives.WriteUInt16BigEndian(frame[5..], parameter);
        BinaryPrimitives.WriteUInt16BigEndian(frame[7..], ComputeChecksum(frame.Slice(1, 6)));
        frame[9] = Yx5200UartConstants.EndMarker;
        foreach (byte value in frame)
            _txBytes.Enqueue(value);
    }
}
