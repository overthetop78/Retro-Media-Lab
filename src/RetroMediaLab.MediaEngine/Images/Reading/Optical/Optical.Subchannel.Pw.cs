using RetroMediaLab.MediaEngine.Constants;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

internal static class OpticalSubchannelPw
{
    internal static void Interleave(
        ReadOnlySpan<byte> buffer,
        int within,
        Span<byte> destination)
    {
        for (int i = 0; i < destination.Length; i++)
        {
            int bit = within + i;
            int value = 0;

            for (int channel = 0; channel < OpticalSectorConstants.SubchannelCount; channel++)
            {
                value |=
                    ((buffer[channel * OpticalSubchannelQ.PacketSize + (bit >> 3)]
                        >> (7 - (bit & 7))) & 1)
                    << (7 - channel);
            }

            destination[i] = (byte)value;
        }
    }
    internal static void Deinterleave(
        ReadOnlySpan<byte> interleaved,
        Span<byte> separated)
    {
        if (interleaved.Length !=
            OpticalSectorConstants.SubchannelSize)
        {
            throw new ArgumentOutOfRangeException(
                nameof(interleaved));
        }

        if (separated.Length !=
            OpticalSectorConstants.SubchannelSize)
        {
            throw new ArgumentOutOfRangeException(
                nameof(separated));
        }

        Span<byte> result = stackalloc byte[OpticalSectorConstants.SubchannelSize];
        result.Clear();

        for (int symbol = 0;
            symbol < OpticalSectorConstants.SubchannelSize;
            symbol++)
        {
            byte value = interleaved[symbol];

            int byteIndex = symbol >> 3;
            int bitMask = 0x80 >> (symbol & 7);

            for (int channel = 0; channel < OpticalSectorConstants.SubchannelCount; channel++)
            {
                if ((value & (0x80 >> channel)) != 0)
                {
                    result[channel * OpticalSubchannelQ.PacketSize + byteIndex] |=
                        (byte)bitMask;
                }
            }
        }
        result.CopyTo(separated);
    }
}
