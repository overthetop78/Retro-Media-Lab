using System.Buffers.Binary;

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
            RejectFrame(Yx5200Error.InvalidSerialFrame);
            return;
        }

        bool shortFrame = !_requireChecksum;
        int frameLength = shortFrame ? Yx5200UartConstants.ShortFrameLength : Yx5200UartConstants.FrameLength;
        if (_rxCounter != frameLength)
            return;

        if (value != Yx5200UartConstants.EndMarker)
        {
            RejectFrame(Yx5200Error.InvalidSerialFrame);
            return;
        }
        if (!shortFrame
            && BinaryPrimitives.ReadUInt16BigEndian(_rxBuffer.AsSpan(Yx5200UartConstants.ChecksumOffset))
                != ComputeChecksum(_rxBuffer.AsSpan(1, 6)))
        {
            RejectFrame(Yx5200Error.ChecksumMismatch);
            return;
        }

        _rxCounter = 0;
        ProcessReceivedCommand();
    }

    private void RejectFrame(Yx5200Error error)
    {
        QueueResponse(Yx5200UartConstants.ErrorResponse, (ushort)error);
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
