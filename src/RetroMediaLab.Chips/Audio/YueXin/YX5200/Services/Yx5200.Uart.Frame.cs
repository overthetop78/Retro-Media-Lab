using System.Buffers.Binary;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Constants;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private void ReceiveByteCompleted()
    {
        byte value = _rxBuffer[_rxCounter];
        if (_rxCounter == 0 && value != Yx5200UartConstants.StartMarker)
            return;

        _rxCounter++;
        if ((_rxCounter == 2 && value != Yx5200UartConstants.Version)
            || (_rxCounter == 3 && value != Yx5200UartConstants.PayloadLength))
        {
            RejectFrame(3);
            return;
        }

        bool shortFrame = !_requireChecksum
            && _rxCounter == Yx5200UartConstants.ShortFrameLength
            && value == Yx5200UartConstants.EndMarker;
        if (!shortFrame && _rxCounter != Yx5200UartConstants.FrameLength)
            return;

        if (value != Yx5200UartConstants.EndMarker)
        {
            RejectFrame(3);
            return;
        }
        if (!shortFrame && _requireChecksum
            && BinaryPrimitives.ReadUInt16BigEndian(_rxBuffer.AsSpan(Yx5200UartConstants.ChecksumOffset))
                != ComputeChecksum(_rxBuffer.AsSpan(1, 6)))
        {
            RejectFrame(4);
            return;
        }

        _rxCounter = 0;
        ProcessReceivedCommand();
    }

    private void RejectFrame(ushort error)
    {
        QueueResponse(0x40, error);
        // Keep a possible frame prefix received after the damaged frame's start.
        for (int next = 1; next < _rxCounter; next++)
        {
            int count = _rxCounter - next;
            if (_rxBuffer[next] != Yx5200UartConstants.StartMarker
                || (count >= 2 && _rxBuffer[next + 1] != Yx5200UartConstants.Version)
                || (count >= 3 && _rxBuffer[next + 2] != Yx5200UartConstants.PayloadLength))
                continue;
            _rxBuffer.AsSpan(next, count).CopyTo(_rxBuffer);
            _rxCounter = (byte)count;
            return;
        }
        _rxCounter = 0;
    }
}
