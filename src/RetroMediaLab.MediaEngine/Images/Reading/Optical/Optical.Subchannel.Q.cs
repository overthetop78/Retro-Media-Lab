using System.Buffers.Binary;
using RetroMediaLab.MediaEngine.Constants;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

public static class OpticalSubchannelQ
{
    public const int PacketSize = 12;
    public const int PayloadSize = 10;

    private const byte QMask = 0x40;
    private const ushort CrcPolynomial = 0x1021;

    public static ushort ComputeChecksum(
        ReadOnlySpan<byte> data)
    {
        ushort crc = 0;

        foreach (byte value in data)
        {
            crc ^= (ushort)(value << 8);

            for (int bit = 0; bit < 8; bit++)
            {
                crc = unchecked((ushort)(
                    (crc << 1) ^
                    ((crc & 0x8000) != 0
                        ? CrcPolynomial
                        : 0)));
            }
        }

        return unchecked((ushort)~crc);
    }

    public static bool TryDecode(
        ReadOnlySpan<byte> interleaved,
        Span<byte> packet)
    {
        if (interleaved.Length !=
                OpticalSectorConstants.SubchannelSize ||
            packet.Length < PacketSize)
        {
            return false;
        }

        Span<byte> q = packet[..PacketSize];

        q.Clear();

        for (int i = 0; i < interleaved.Length; i++)
        {
            if ((interleaved[i] & QMask) != 0)
            {
                q[i >> 3] |=
                    (byte)(0x80 >> (i & 7));
            }
        }

        return BinaryPrimitives.ReadUInt16BigEndian(
            q[PayloadSize..]) ==
            ComputeChecksum(q[..PayloadSize]);
    }
}
