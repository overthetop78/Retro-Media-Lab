using System.Buffers.Binary;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

public sealed partial class OpticalDiscSession
{
    private void WritePositionSubchannel(int trackIndex, long relativeSector, uint fad, Span<byte> destination)
    {
        var track = _tracks[trackIndex];
        bool leadOut = relativeSector >= track.SectorCount + track.PostgapSectors;
        bool pause = relativeSector < 0 || relativeSector >= track.SectorCount;
        destination.Fill(pause ? (byte)0x80 : (byte)0);
        int index = relativeSector < 0 ? 0 : 1;
        for (int i = 0; i < track.Indexes.Count; i++)
        {
            var item = track.Indexes[i];
            if (item.RelativeSector <= relativeSector) index = item.Number;
        }
        long relative = relativeSector < 0 ? -relativeSector - 1 : relativeSector;
        if (leadOut) relative -= track.SectorCount + track.PostgapSectors;
        Span<byte> q = stackalloc byte[12];
        q.Clear();
        q[0] = Tracks[trackIndex].ControlAddress;
        q[1] = leadOut ? (byte)0xAA : Bcd(track.TrackNumber);
        q[2] = Bcd(index);
        WriteMsf(relative, q[3..6]);
        WriteMsf(fad, q[7..10]);
        BinaryPrimitives.WriteUInt16BigEndian(
            q[OpticalSubchannelQ.PayloadSize..],
            OpticalSubchannelQ.ComputeChecksum(
                q[..OpticalSubchannelQ.PayloadSize]));
        for (int i = 0; i < 96; i++) destination[i] |= (byte)(((q[i >> 3] >> (7 - (i & 7))) & 1) << 6);
    }
    private static byte Bcd(long value) => unchecked((byte)((value / 10 << 4) | value % 10));
    private static void WriteMsf(long frames, Span<byte> destination)
    {
        destination[0] = Bcd(frames / 4500); destination[1] = Bcd(frames / 75 % 60); destination[2] = Bcd(frames % 75);
    }
}
