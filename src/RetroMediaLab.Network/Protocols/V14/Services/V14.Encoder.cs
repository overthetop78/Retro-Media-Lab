using System.IO;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.V14;
public sealed partial class V14Encoder : ModemBufferedTransformer
{
    public void SetStopBits(int txStopBits) => _txStopBits = txStopBits;
    private byte _txCurByte;
    private uint _txBitCount;
    private int _txStopBits = 1;
    public override void Write(byte value)
    {
        TransmitBit(0);
        for (int i = 0; i < 8; i++)
        {
            TransmitBit((byte)(value & 1));
            value >>= 1;
        }

        for (int i = 0; i < _txStopBits; i++)
            TransmitBit(1);
    }

    public void Flush()
    {
        if (_txBitCount != 0)
        {
            while (_txBitCount != 0)
                TransmitBit(1);
        }
        else
        {
            for (int i = 0; i < 8; i++)
                TransmitBit(1);
        }
    }

    public override void Reset()
    {
        base.Reset();
        _txCurByte = 0;
        _txBitCount = 0;
        _txStopBits = 1;
    }

    private void TransmitBit(byte value)
    {
        _txCurByte = (byte)((_txCurByte >> 1) | (value << 7));
        _txBitCount++;
        if (_txBitCount == 8)
        {
            Buffer.Enqueue(_txCurByte);
            _txCurByte = 0;
            _txBitCount = 0;
        }
    }

    public override void CaptureContext(BinaryWriter writer)
    {
        base.CaptureContext(writer);
        writer.Write(_txCurByte);
        writer.Write(_txBitCount);
        writer.Write(_txStopBits);
    }

    public override void RestoreContext(BinaryReader reader)
    {
        base.RestoreContext(reader);
        _txCurByte = reader.ReadByte();
        _txBitCount = reader.ReadUInt32();
        _txStopBits = reader.ReadInt32();
    }
}
