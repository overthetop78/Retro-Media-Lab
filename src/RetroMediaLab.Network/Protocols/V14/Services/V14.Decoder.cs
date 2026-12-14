using System.Diagnostics;
using System.IO;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.V14;
public sealed partial class V14Decoder : ModemBufferedTransformer
{
    private enum RxState
    {
        Idle,
        Receiving,
        StopBit
    }

    private byte _rxCurByte;
    private RxState _rxState = RxState.Idle;
    private uint _rxBitCount;
    private int _charsSinceMissingStop;
    private int _rxStopBits;
    private int _maxStopBits;
    public override void Write(byte value)
    {
        for (int i = 0; i < 8; i++)
        {
            if (_rxState == RxState.StopBit)
            {
                if ((value & 1) == 0)
                {
                    if (_charsSinceMissingStop < 4)
                        Trace.TraceInformation($"{ModemProtocolDiagnostics.WriteMessage2}{_charsSinceMissingStop}{ModemProtocolDiagnostics.WriteMessage3}");
                    _charsSinceMissingStop = 0;
                    _rxState = RxState.Receiving;
                    _rxBitCount = 0;
                    _maxStopBits = Math.Max(_maxStopBits, _rxStopBits);
                }
                else
                {
                    _rxStopBits = 1;
                    _rxState = RxState.Idle;
                }
            }
            else if (_rxState == RxState.Idle)
            {
                if ((value & 1) == 0)
                {
                    _rxState = RxState.Receiving;
                    _rxBitCount = 0;
                    _maxStopBits = Math.Max(_maxStopBits, _rxStopBits);
                }
                else
                    _rxStopBits++;
            }
            else
            {
                _rxCurByte = (byte)((_rxCurByte >> 1) | ((value & 1) << 7));
                _rxBitCount++;
                if (_rxBitCount == 8)
                {
                    _rxState = RxState.StopBit;
                    Buffer.Enqueue(_rxCurByte);
                    _charsSinceMissingStop++;
                    _rxStopBits = 0;
                }
            }

            value >>= 1;
        }
    }

    public int ReceivedStopBits()
    {
        int max = _maxStopBits;
        _maxStopBits = 0;
        return max;
    }

    public override void Reset()
    {
        base.Reset();
        _rxCurByte = 0;
        _rxState = RxState.Idle;
        _rxBitCount = 0;
        _charsSinceMissingStop = 0;
        _rxStopBits = 0;
        _maxStopBits = 0;
    }

    public override void CaptureContext(BinaryWriter writer)
    {
        base.CaptureContext(writer);
        writer.Write(_rxCurByte);
        writer.Write((int)_rxState);
        writer.Write(_rxBitCount);
        writer.Write(_charsSinceMissingStop);
        writer.Write(_rxStopBits);
        writer.Write(_maxStopBits);
    }

    public override void RestoreContext(BinaryReader reader)
    {
        base.RestoreContext(reader);
        _rxCurByte = reader.ReadByte();
        _rxState = (RxState)reader.ReadInt32();
        _rxBitCount = reader.ReadUInt32();
        _charsSinceMissingStop = reader.ReadInt32();
        _rxStopBits = reader.ReadInt32();
        _maxStopBits = reader.ReadInt32();
    }
}
