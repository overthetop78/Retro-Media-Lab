using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    // Host resource protection only: this is not an emulated hardware FIFO capacity.
    public bool HostTransmitOverflowed { get; private set; }

    public int UartBaudRate => Yx5200UartConstants.BaudRate;

    /// <summary>Returns the next TX level; the owner calls once per UART bit period.</summary>
    public bool ClockTransmitBit()
    {
        if (_txCycle == Yx5200UartConstants.IdleCycle)
        {
            if (!_txBytes.TryDequeue(out _txByte))
                return true;
            _txCycle = Yx5200UartConstants.FirstDataCycle;
            return false;
        }
        if (_txCycle < Yx5200UartConstants.StopCycle)
            return (_txByte & (1 << (_txCycle++ - 1))) != 0;
        _txCycle = Yx5200UartConstants.IdleCycle;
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
        frame[Yx5200UartConstants.VersionOffset] = Yx5200UartConstants.Version;
        frame[Yx5200UartConstants.PayloadLengthOffset] = Yx5200UartConstants.PayloadLength;
        frame[Yx5200UartConstants.CommandOffset] = command;
        frame[Yx5200UartConstants.FeedbackOffset] = 0;
        BinaryPrimitives.WriteUInt16BigEndian(frame[Yx5200UartConstants.ParameterHighOffset..], parameter);
        BinaryPrimitives.WriteUInt16BigEndian(frame[Yx5200UartConstants.ChecksumOffset..], ComputeChecksum(frame.Slice(Yx5200UartConstants.VersionOffset, Yx5200UartConstants.PayloadLength)));
        frame[Yx5200UartConstants.FrameLength - 1] = Yx5200UartConstants.EndMarker;
        foreach (byte value in frame)
            _txBytes.Enqueue(value);
    }
}
