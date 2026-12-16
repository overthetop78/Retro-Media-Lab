using System.Buffers.Binary;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Constants;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

public sealed partial class OpticalDiscSession
{
    private byte[]? _playbackSubchannel;
    private byte[]? _playbackData, _playbackAudio, _playbackLogical, _playbackRaw;
    private int _playbackDataTrack = -1, _playbackAudioTrack = -1, _playbackRawTrack = -1;
    private long _playbackDataIndex = long.MinValue, _playbackAudioIndex = long.MinValue, _playbackRawIndex = long.MinValue;

    /// <summary>Finds a recorded track by absolute LBA. Gaps outside recorded tracks return -1.</summary>
    public int FindTrack(long lba)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        for (int i = _tracks.Length - 1; i >= 0; i--)
            if (lba >= _tracks[i].FirstSector && lba - _tracks[i].FirstSector < _tracks[i].SectorCount)
                return i;
        return -1;
    }

    public int FindStoredTrack(long lba)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        for (int i = _tracks.Length - 1; i >= 0; i--)
        {
            long relative = lba - _tracks[i].FirstSector;
            if (relative >= -_tracks[i].StoredPregapSectors && relative < _tracks[i].SectorCount)
                return i;
        }
        return -1;
    }

    /// <summary>
    /// Synchronous playback access for serial emulation consumers. With an XA subheader request,
    /// the destination receives bytes following that subheader, including recorded EDC/ECC when requested.
    /// The caller serializes playback accesses on this session.
    /// </summary>
    public void ReadDataSector(long lba, Span<byte> destination, Span<byte> subheader, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        int index = FindTrack(lba);
        if (index < 0 || _tracks[index].IsAudio)
        {
            destination.Clear();
            subheader.Clear();
            return;
        }
        var track = _tracks[index];
        long relative = lba - track.FirstSector;
        bool mode2 = track.Mode is OpticalTrackMode.Mode2Raw2352 or OpticalTrackMode.Mode2Data2336
            or OpticalTrackMode.Mode2Form1Data2048 or OpticalTrackMode.Mode2Form2Data2324 or OpticalTrackMode.Mode2FormMixData2336;
        if (mode2 && subheader.IsEmpty && destination.Length is OpticalSectorConstants.Mode2Form1DataSize or OpticalSectorConstants.Mode2Form2DataSize)
        {
            _playbackLogical ??= new byte[OpticalSectorConstants.Mode2Form2DataSize];
            ReadUserSectorAsync(index, relative, _playbackLogical.AsMemory(0, destination.Length), cancellationToken).GetAwaiter().GetResult();
            _playbackLogical.AsSpan(0, destination.Length).CopyTo(destination);
            return;
        }
        byte[] source;
        int offset, available;
        if (mode2 && !subheader.IsEmpty)
        {
            _playbackRaw ??= new byte[OpticalSectorConstants.RawSectorWithSubchannelsSize];
            if (_playbackRawTrack != index || _playbackRawIndex != relative)
            {
                ReadRawSectorAsync(index, relative, checked((uint)(lba + OpticalSectorConstants.CdLeadInSectors)), _playbackRaw, cancellationToken).GetAwaiter().GetResult();
                _playbackRawTrack = index;
                _playbackRawIndex = relative;
            }
            _playbackRaw.AsSpan(OpticalSectorConstants.Mode2RawUserDataOffset, subheader.Length).CopyTo(subheader);
            source = _playbackRaw;
            offset = OpticalSectorConstants.XaRawDataOffset;
            available = OpticalSectorConstants.XaDataAndParitySize;
        }
        else
        {
            source = ReadPlaybackSector(index, relative, ref _playbackData, ref _playbackDataTrack, ref _playbackDataIndex, cancellationToken);
            offset = track.UserDataOffset;
            available = track.UserDataLength;
            subheader.Clear();
        }
        int count = Math.Min(destination.Length, available);
        source.AsSpan(offset, count).CopyTo(destination);
        destination[count..].Clear();
    }

    /// <summary>Decodes interleaved stereo PCM, including stored INDEX 00 audio and silence outside the stored range.</summary>
    public int ReadAudio(int trackIndex, long sampleFrame, Span<short> destination, CancellationToken cancellationToken = default)
    {
        CheckPlayback(cancellationToken);
        if ((destination.Length & 1) != 0)
            throw new ArgumentException(OpticalSectorConstants.StereoSamplesRequired, nameof(destination));
        if ((uint)trackIndex >= _tracks.Length)
        {
            destination.Clear();
            return 0;
        }
        var track = _tracks[trackIndex];
        if (!track.IsAudio && (sampleFrame >= 0 || track.StoredPregapSectors == 0 || track.StoredPregapMode != OpticalTrackMode.Audio))
        {
            destination.Clear();
            return 0;
        }
        bool bigEndian = AudioBigEndian;
        int completed = 0, requested = destination.Length / OpticalSectorConstants.AudioChannels;
        while (completed < requested)
        {
            cancellationToken.ThrowIfCancellationRequested();
            long frame = sampleFrame + completed;
            long sector = Math.DivRem(frame, OpticalSectorConstants.AudioFramesPerSector, out long inSector);
            if (inSector < 0) { sector--; inSector += OpticalSectorConstants.AudioFramesPerSector; }
            int count = Math.Min(requested - completed, OpticalSectorConstants.AudioFramesPerSector - (int)inSector);
            Span<short> samples = destination.Slice(completed * OpticalSectorConstants.AudioChannels, count * OpticalSectorConstants.AudioChannels);
            if (sector < -track.StoredPregapSectors || sector >= track.SectorCount || track.GetStoredMode(sector) != OpticalTrackMode.Audio)
                samples.Clear();
            else
            {
                byte[] source = ReadPlaybackSector(trackIndex, sector, ref _playbackAudio, ref _playbackAudioTrack, ref _playbackAudioIndex, cancellationToken);
                int offset = checked(track.GetStoredUserDataOffset(sector) + (int)inSector * OpticalSectorConstants.AudioBytesPerFrame);
                for (int i = 0; i < samples.Length; i++)
                {
                    ReadOnlySpan<byte> value = source.AsSpan(offset + i * OpticalSectorConstants.AudioBytesPerSample, OpticalSectorConstants.AudioBytesPerSample);
                    samples[i] = bigEndian ? BinaryPrimitives.ReadInt16BigEndian(value) : BinaryPrimitives.ReadInt16LittleEndian(value);
                }
            }
            completed += count;
        }
        return completed;
    }

    public void ReadSubchannel(
        long lba,
        Span<byte> destination,
        CancellationToken cancellationToken = default)
    {
        CheckPlayback(cancellationToken);

        destination.Clear();

        int index = FindStoredTrack(lba);

        if (index < 0 || destination.IsEmpty)
        {
            return;
        }

        long relative = lba - _tracks[index].FirstSector;
        if (!_tracks[index].HasSubchannels &&
            !(relative < 0 && _tracks[index].HasStoredSubchannel(relative)))
            return;
        int count = Math.Min(destination.Length, OpticalSectorConstants.SubchannelSize);

        if (relative >= 0 && _cachedSubchannels is { } cached && cached[index] is { } data)
        {
            int width = _tracks[index].SubchannelBytesPerSector;
            ReadOnlySpan<byte> stored = data.AsSpan(checked((int)(relative * width)), width);

            if (width == OpticalSectorConstants.SubchannelSize)
                stored[..count].CopyTo(destination);
            else if (width == OpticalSectorConstants.Q16SubchannelSize)
                InterleaveQ(stored, destination[..count]);
            else
                throw new NotSupportedException();

            return;
        }

        _playbackSubchannel ??= new byte[OpticalSectorConstants.SubchannelSize];
        uint fad = checked((uint)(lba + OpticalSectorConstants.CdLeadInSectors));

        ReadFrameSubchannelAsync(
            index,
            relative,
            fad,
            _playbackSubchannel,
            cancellationToken)
            .GetAwaiter().GetResult();

        _playbackSubchannel.AsSpan(0, count)
            .CopyTo(destination);
    }

    private byte[] ReadPlaybackSector(int track, long sector, ref byte[]? buffer, ref int cachedTrack, ref long cachedIndex, CancellationToken cancellationToken)
    {
        buffer ??= new byte[_tracks.Max(value => value.StoredSectorSize)];
        if (cachedTrack != track || cachedIndex != sector)
        {
            ReadStoredSectorAsync(track, sector, buffer.AsMemory(0, _tracks[track].StoredSectorSize), cancellationToken).GetAwaiter().GetResult();
            cachedTrack = track;
            cachedIndex = sector;
        }
        return buffer;
    }

    private void CheckPlayback(CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
    }
}
