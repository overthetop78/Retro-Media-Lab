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
    private void AckIFrame(int seqNum)
    {
        if (V42Sequence.LessThanOrEqual(_txSeqAck, seqNum))
        {
            for (int seq = V42Sequence.Decrement(_txSeqAck); V42Sequence.LessThanOrEqual(seq, V42Sequence.Decrement(seqNum)); seq = V42Sequence.Increment(seq))
                _sentIFrames.Remove(seq);
            _txSeqAck = unchecked((byte)seqNum);
        }
        else
            Trace.TraceWarning($"{ModemProtocolDiagnostics.AckIFrameMessage4}{seqNum}{ModemProtocolDiagnostics.AckIFrameMessage5}{_txSeqAck}");
    }
}
