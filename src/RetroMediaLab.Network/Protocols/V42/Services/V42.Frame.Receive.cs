using System.Diagnostics;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.V42;
public sealed partial class V42Protocol : IModemInStream, IModemOutStream
{
    private void HandleFrame()
    {
        if (!_hdlcDecoder.FrameAvailable())
            return;
        List<byte> rxFrame = _hdlcDecoder.GetFrame();
        if (rxFrame.Count < 2)
        {
            Trace.TraceWarning($"{ModemProtocolDiagnostics.HandleFrameMessage6}{rxFrame.Count}{ModemProtocolDiagnostics.HandleFrameMessage7}");
            return;
        }

        if ((rxFrame[0] & 1) == 0)
        {
            Trace.TraceWarning(ModemProtocolDiagnostics.HandleFrameMessage8);
            return;
        }

        if ((rxFrame[0] >> 2) != 0)
        {
            Trace.TraceWarning($"{ModemProtocolDiagnostics.HandleFrameMessage9}{rxFrame[0] >> 2:x2}");
            return;
        }

        if ((rxFrame[1] & 3) != 3 && rxFrame[1] != 0x0d)
            AckIFrame(rxFrame[2] >> 1);
        _inactivityTimer.Start();
        switch (rxFrame[1] & 0xef)
        {
            case 0x01:
                if (!_receiverReady)
                    Trace.TraceInformation(ModemProtocolDiagnostics.HandleFrameMessage10);
                _receiverReady = true;
                break;
            case 0x05:
                if (_receiverReady)
                    Trace.TraceWarning(ModemProtocolDiagnostics.HandleFrameMessage11);
                _receiverReady = false;
                break;
            case 0x09:
                _receiverReady = true;
                HandleReject(rxFrame[2]);
                break;
            case 0x0d:
                Trace.TraceWarning(ModemProtocolDiagnostics.HandleFrameMessage12);
                break;
            case 0x6f:
                HandleSabme(rxFrame[0], rxFrame[1]);
                break;
            case 0x0f:
                break;
            case 0x03:
                Trace.TraceWarning(ModemProtocolDiagnostics.HandleFrameMessage13);
                break;
            case 0x43:
                HandleDisc(rxFrame[0]);
                break;
            case 0x63:
                _receiverReady = true;
                break;
            case 0x87:
                Trace.TraceWarning(ModemProtocolDiagnostics.HandleFrameMessage14);
                break;
            case 0xaf:
                HandleXid(rxFrame);
                break;
            case 0xe3:
                break;
            default:
                if ((rxFrame[1] & 1) != 0)
                {
                    Trace.TraceWarning($"{ModemProtocolDiagnostics.HandleFrameMessage15}{rxFrame[1]:x2}");
                    return;
                }

                if (_phase != Phase.Connected)
                {
                    Trace.TraceWarning(ModemProtocolDiagnostics.HandleFrameMessage16);
                    return;
                }

                HandleIFrame(rxFrame);
                break;
        }
    }

    private void HandleIFrame(IReadOnlyList<byte> rxFrame)
    {
        int seqNum = rxFrame[1] >> 1;
        if (seqNum != _rxSeqNum)
        {
            Trace.TraceInformation($"{ModemProtocolDiagnostics.HandleIFrameMessage17}{seqNum}{ModemProtocolDiagnostics.HandleIFrameMessage18}{_rxSeqNum}");
            SendFrame([rxFrame[0], 9, _rxSeqNum]);
            return;
        }

        _rxSeqNum = (byte)V42Sequence.Increment(_rxSeqNum);
        if (_compressionEnabled)
        {
            try
            {
                for (int i = 3; i < rxFrame.Count; i++)
                    _decompressor.Write(rxFrame[i]);
                while (true)
                {
                    int value = _decompressor.Read();
                    if (value == -1)
                        break;
                    _outputStream.Write(unchecked((byte)value));
                }
            }
            catch (V42BisException)
            {
                SendFrame([1, 0x43]);
                _phase = Phase.Release;
                _sentIFrames.Clear();
                return;
            }
        }
        else
        {
            for (int i = 3; i < rxFrame.Count; i++)
                _outputStream.Write(rxFrame[i]);
        }

        if ((rxFrame[2] & 1) != 0 || _inputStream.Available() == 0)
            SendFrame([rxFrame[0], 1, (byte)((_rxSeqNum << 1) | (rxFrame[2] & 1))]);
    }

    private void HandleReject(byte control2)
    {
        int sequence = control2 >> 1;
        Trace.TraceInformation($"{ModemProtocolDiagnostics.HandleRejectMessage19}{sequence}");
        while (V42Sequence.LessThanOrEqual(sequence, V42Sequence.Decrement(_txSeqNum)))
        {
            if (!_sentIFrames.TryGetValue(sequence, out List<byte>? frame))
            {
                Trace.TraceWarning(ModemProtocolDiagnostics.HandleRejectMessage20);
                continue;
            }

            frame[2] = (byte)(_rxSeqNum << 1);
            SendFrame(frame);
            sequence = V42Sequence.Increment(sequence);
        }
    }
}
