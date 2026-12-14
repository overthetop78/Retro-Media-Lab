using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.V42;
public sealed partial class V42Protocol : IModemInStream, IModemOutStream
{
    private void SendIFrame()
    {
        if (!_receiverReady || _inputStream.Available() == 0)
            return;
        int window = _txSeqNum - _txSeqAck;
        if (window < 0)
            window += 128;
        if (window >= _txWindow)
            return;
        List<byte> frame = new(_inputStream.Available() + 3);
        frame.Add(1);
        frame.Add((byte)(_txSeqNum << 1));
        _txSeqNum = (byte)V42Sequence.Increment(_txSeqNum);
        frame.Add((byte)(_rxSeqNum << 1));
        if (_compressionEnabled)
        {
            while (_compressor.Available() < unchecked((int)_txMaxSize))
            {
                int value = _inputStream.Read();
                if (value == -1)
                    break;
                _compressor.Write(unchecked((byte)value));
            }

            _compressor.Flush();
            while ((uint)(frame.Count - 3) < _txMaxSize)
            {
                int value = _compressor.Read();
                if (value == -1)
                    break;
                frame.Add((byte)(value & 0xff));
            }

            if (frame.Count == 3)
            {
                _txSeqNum = (byte)V42Sequence.Decrement(_txSeqNum);
                return;
            }
        }
        else
        {
            while ((uint)(frame.Count - 3) < _txMaxSize)
            {
                int value = _inputStream.Read();
                if (value == -1)
                    break;
                frame.Add((byte)(value & 0xff));
            }
        }

        SendFrame(frame);
        _sentIFrames[frame[1] >> 1] = frame;
    }
}
