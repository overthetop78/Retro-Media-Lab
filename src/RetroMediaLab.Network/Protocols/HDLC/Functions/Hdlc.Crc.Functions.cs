using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.HDLC;
public static class HdlcCrcFunctions
{
    public static ushort Calculate(IReadOnlyList<byte> data, int length = 0)
    {
        if (length == 0)
            length = data.Count;
        ushort crc = 0xffff;
        for (int i = 0; i < length; i++)
        {
            ushort word = (ushort)((crc ^ data[i]) & 0xff);
            word = (ushort)(word ^ ((word << 4) & 0xff));
            word = (ushort)((word << 8) ^ (word << 3) ^ (word >> 4));
            crc = (ushort)((crc >> 8) ^ word);
        }

        return (ushort)(crc ^ 0xffff);
    }
}
