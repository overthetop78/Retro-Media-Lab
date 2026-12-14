using System.IO;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.HDLC;
public sealed partial class HdlcEncoder : ModemBufferedTransformer
{
    public override void Write(byte value)
    {
    }

    private uint _txBitBuffer;
    private int _txBitCount;
    public void SendFrame(IReadOnlyList<byte> data)
    {
        SendFlag();
        foreach (byte value in data)
            SendByte(value);
        ushort crc = HdlcCrcFunctions.Calculate(data);
        SendByte((byte)(crc & 0xff));
        SendByte((byte)(crc >> 8));
        SendFlag();
    }

    public void SendFlag()
    {
        _txBitBuffer |= 0x7eu << (8 + _txBitCount);
        _txBitBuffer >>= 8;
        Buffer.Enqueue((byte)(_txBitBuffer & 0xff));
    }

    private void SendByte(byte value)
    {
        _txBitBuffer |= (uint)value << (8 + _txBitCount);
        uint mask = 0x1f0u << _txBitCount;
        for (int i = 0; i < 8; i++)
        {
            if ((_txBitBuffer & mask) == mask)
            {
                uint leftShiftMask = 0xffffffffu << (8 + _txBitCount + i + 1);
                _txBitBuffer = ((_txBitBuffer & leftShiftMask) << 1) | (_txBitBuffer & ~leftShiftMask);
                _txBitCount++;
                mask <<= 1;
            }

            mask <<= 1;
        }

        _txBitCount += 8;
        while (_txBitCount >= 8)
        {
            _txBitBuffer >>= 8;
            Buffer.Enqueue((byte)(_txBitBuffer & 0xff));
            _txBitCount -= 8;
        }
    }

    public override void Reset()
    {
        base.Reset();
        _txBitCount = 0;
        _txBitBuffer = 0;
    }

    public override void CaptureContext(BinaryWriter writer)
    {
        base.CaptureContext(writer);
        writer.Write(_txBitBuffer);
        writer.Write(_txBitCount);
    }

    public override void RestoreContext(BinaryReader reader)
    {
        base.RestoreContext(reader);
        _txBitBuffer = reader.ReadUInt32();
        _txBitCount = reader.ReadInt32();
    }
}
