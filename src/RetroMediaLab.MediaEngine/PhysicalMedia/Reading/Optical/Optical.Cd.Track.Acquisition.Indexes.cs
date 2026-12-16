using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Images.Reading.Optical;

namespace RetroMediaLab.MediaEngine.PhysicalMedia.Reading.Optical;

public sealed partial class OpticalCdTrackAcquisition
{
    private static void CollectTrackIndex(
        uint lba,
        ReadOnlySpan<byte> subchannels,
        Dictionary<int, SortedDictionary<int, long>> indexes)
    {
        Span<byte> q =
            stackalloc byte[OpticalSubchannelQ.PacketSize];

        if (!OpticalSubchannelQ.TryDecode(subchannels, q))
            return;

        if ((q[0] & OpticalCdAcquisitionConstants.PositionAdrMask) != OpticalCdAcquisitionConstants.PositionAdr)
            return;

        if (!TryDecodeBcd(q[OpticalCdAcquisitionConstants.QAbsoluteMinuteOffset], out int minute) ||
            !TryDecodeBcd(q[OpticalCdAcquisitionConstants.QAbsoluteSecondOffset], out int second) ||
            !TryDecodeBcd(q[OpticalCdAcquisitionConstants.QAbsoluteFrameOffset], out int frame))
            return;

        if (second >= OpticalCdAcquisitionConstants.SecondsPerMinute ||
            frame >= OpticalCdAcquisitionConstants.FramesPerSecond ||
            MsfToLba(minute, second, frame) != lba)
            return;

        if (!TryDecodeBcd(q[OpticalCdAcquisitionConstants.TrackNumberOffset], out int track) ||
            !TryDecodeBcd(q[OpticalCdAcquisitionConstants.IndexNumberOffset], out int index))
        {
            return;
        }

        if (track is < 1 or > OpticalCdAcquisitionConstants.MaximumTrackNumber)
            return;

        if (!indexes.TryGetValue(track, out var trackIndexes))
        {
            trackIndexes = new SortedDictionary<int, long>();

            indexes.Add(track, trackIndexes);
        }

        trackIndexes.TryAdd(index, lba);
    }

    private static bool TryDecodeBcd(
        byte value,
        out int result)
    {
        int high = value >> OpticalCdAcquisitionConstants.BcdNibbleBits;
        int low = value & OpticalCdAcquisitionConstants.BcdNibbleMask;

        result = high * OpticalCdAcquisitionConstants.BcdDecimalRadix + low;

        return high <= OpticalCdAcquisitionConstants.BcdMaximumDigit && low <= OpticalCdAcquisitionConstants.BcdMaximumDigit;
    }

    private static OpticalTrackIndex[] ResolveTrackIndexes(
        int trackNumber,
        uint indexOne,
        Dictionary<int, SortedDictionary<int, long>> indexes)
    {
        if (!indexes.TryGetValue(
                trackNumber,
                out var recorded))
        {
            return [new OpticalTrackIndex(OpticalCdAcquisitionConstants.IndexOne, indexOne)];
        }

        recorded[OpticalCdAcquisitionConstants.IndexOne] = indexOne;

        return recorded
            .Select(pair => new OpticalTrackIndex(
                pair.Key,
                pair.Value))
            .ToArray();
    }
}
