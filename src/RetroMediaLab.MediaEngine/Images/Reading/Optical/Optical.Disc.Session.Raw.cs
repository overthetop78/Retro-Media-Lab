using System.Buffers;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Enums;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

public sealed partial class OpticalDiscSession
{
    /// <summary>Reconstructs only absent fields; recorded raw bytes always take precedence.</summary>
    public ValueTask ReadRawSectorAsync(int trackIndex, long relativeSector, uint frameAddress,
        Memory<byte> destination, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        if (destination.Length is not (2352 or 2448)) throw new ArgumentException("A CD frame requires 2352 or 2448 bytes.", nameof(destination));
        OpticalTrackDescriptor track = _tracks[trackIndex];
        destination.Span.Clear();
        bool stored = relativeSector >= -track.StoredPregapSectors && relativeSector < track.SectorCount;
        if (!stored)
        {
            Span<byte> sector = destination.Span;

            switch (track.Mode)
            {
                case OpticalTrackMode.Audio:
                    break;

                case OpticalTrackMode.Mode1Data2048:
                case OpticalTrackMode.Mode1Raw2352:
                    OpticalSectorEncoder.EncodeMode1(
                        frameAddress, sector);
                    break;

                case OpticalTrackMode.Mode2Form1Data2048:
                    OpticalSectorEncoder.EncodeMode2Form1(
                        frameAddress, sector);
                    break;

                case OpticalTrackMode.Mode2Form2Data2324:
                case OpticalTrackMode.Mode2FormMixData2336:
                case OpticalTrackMode.Mode2Raw2352:
                    sector[18] = sector[22] = 0x20;

                    OpticalSectorEncoder.EncodeMode2Form2(
                        frameAddress, sector);
                    break;

                case OpticalTrackMode.Mode2Data2336:
                    OpticalSectorEncoder.EncodeMode2(
                        frameAddress, sector);
                    break;

                default:
                    throw new NotSupportedException(
                        "Unsupported optical track mode.");
            }

            return FinishRawSubchannels(
                trackIndex,
                relativeSector,
                frameAddress,
                destination,
                cancellationToken);
        }
        (int targetOffset, int length) = track.Mode switch
        {
            OpticalTrackMode.Mode1Data2048 => (16, 2048),
            OpticalTrackMode.Mode2Form1Data2048 => (24, 2048),
            OpticalTrackMode.Mode2Form2Data2324 => (24, 2324),
            OpticalTrackMode.Mode2Data2336 or OpticalTrackMode.Mode2FormMixData2336 => (16, 2336),
            OpticalTrackMode.Audio or OpticalTrackMode.Mode1Raw2352 or OpticalTrackMode.Mode2Raw2352 => (0, 2352),
            _ => throw new NotSupportedException("The track cannot be represented as a raw CD frame.")
        };
        int sourceOffset = targetOffset == 0 || track.Mode is OpticalTrackMode.Mode2Data2336 or OpticalTrackMode.Mode2FormMixData2336
            ? 0 : track.UserDataOffset;
        byte[]? rented = null;
        bool continuationOwnsBuffer = false;
        try
        {
            Memory<byte> source = sourceOffset == 0 && track.StoredSectorSize == length
                ? destination.Slice(targetOffset, length)
                : (rented = ArrayPool<byte>.Shared.Rent(track.StoredSectorSize)).AsMemory(0, track.StoredSectorSize);
            ValueTask pending = ReadStoredSectorAsync(trackIndex, relativeSector, source, cancellationToken);
            if (!pending.IsCompletedSuccessfully)
            {
                continuationOwnsBuffer = true;
                return CompleteRawReadAsync(pending, trackIndex, relativeSector, frameAddress, destination,
                    source, sourceOffset, targetOffset, length, rented, cancellationToken);
            }
            pending.GetAwaiter().GetResult();
            if (rented is not null) source.Span.Slice(sourceOffset, length).CopyTo(destination.Span[targetOffset..]);
            FinishRawMain(track, frameAddress, destination.Span);
        }
        finally { if (!continuationOwnsBuffer && rented is not null) ArrayPool<byte>.Shared.Return(rented); }
        return FinishRawSubchannels(trackIndex, relativeSector, frameAddress, destination, cancellationToken);
    }

    private async ValueTask CompleteRawReadAsync(ValueTask pending, int trackIndex, long relativeSector, uint frameAddress,
        Memory<byte> destination, Memory<byte> source, int sourceOffset, int targetOffset, int length,
        byte[]? rented, CancellationToken cancellationToken)
    {
        try
        {
            await pending.ConfigureAwait(false);
            if (rented is not null) source.Span.Slice(sourceOffset, length).CopyTo(destination.Span[targetOffset..]);
            FinishRawMain(_tracks[trackIndex], frameAddress, destination.Span);
        }
        finally { if (rented is not null) ArrayPool<byte>.Shared.Return(rented); }
        await FinishRawSubchannels(trackIndex, relativeSector, frameAddress, destination, cancellationToken).ConfigureAwait(false);
    }

    private void FinishRawMain(OpticalTrackDescriptor track, uint fad, Span<byte> destination)
    {
        switch (track.Mode)
        {
            case OpticalTrackMode.Mode1Data2048: OpticalSectorEncoder.EncodeMode1(fad, destination); break;
            case OpticalTrackMode.Mode2Form1Data2048: OpticalSectorEncoder.EncodeMode2Form1(fad, destination); break;
            case OpticalTrackMode.Mode2Form2Data2324:
                destination[18] = destination[22] = 0x20;
                OpticalSectorEncoder.EncodeMode2Form2(fad, destination); break;
            case OpticalTrackMode.Mode2Data2336:
            case OpticalTrackMode.Mode2FormMixData2336: OpticalSectorEncoder.EncodeMode2(fad, destination); break;
            case OpticalTrackMode.Audio when AudioBigEndian:
                for (int i = 0; i < 2352; i += 2) (destination[i], destination[i + 1]) = (destination[i + 1], destination[i]);
                break;
        }
    }

    private ValueTask FinishRawSubchannels(int trackIndex, long relativeSector, uint fad, Memory<byte> destination, CancellationToken cancellationToken)
        => destination.Length == 2448 ? ReadFrameSubchannelAsync(trackIndex, relativeSector, fad, destination[2352..], cancellationToken) : ValueTask.CompletedTask;
}
