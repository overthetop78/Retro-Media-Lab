using System.Buffers.Binary;
using System.IO;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.CD;
using RetroMediaLab.Emulation.Interfaces;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Media;

/// <summary>Adapts already decoded MediaEngine optical tracks to the emulated drive.</summary>
internal sealed class MediaEngineDisc : ICdDriveMedia, IDisposable
{
    private readonly IEmulationOpticalDisc _image;
    private readonly IEmulationOpticalTrack[] _tracks;
    private readonly CdTrack[] _driveTracks;
    private readonly CancellationToken _cancellation;
    private readonly bool _bigEndianAudio;
    private readonly byte[] _dataSector, _audioSector;
    private readonly byte[] _logicalSector = new byte[2324], _rawSector = new byte[2448];
    private int _rawTrack = -1;
    private long _rawIndex = long.MinValue;
    private int _dataTrack = -1, _audioTrack = -1;
    private long _dataIndex = long.MinValue, _audioIndex = long.MinValue;
    private bool _disposed;
    public IReadOnlyList<CdTrack> Tracks => _driveTracks;
    public int LeadOutLba { get; }
    public bool HasSubchannel => _tracks.Any(track => track.HasSubchannels);
    public bool HasLoopInformation => _tracks.Any(track => track.LoopMode != 0);
    public string FormatId => _image.FormatId;

    private MediaEngineDisc(IEmulationOpticalDisc image, CancellationToken cancellation)
    {
        if (image.MediaProfile is "DVD" or "Dreamcast GD-ROM") throw new NotSupportedException("The Mega-CD drive requires a CD profile.");
        _image = image; _cancellation = cancellation;
        _tracks = image.Tracks.ToArray();
        if (_tracks.Length > 99 || _tracks[0].IsAudio) throw new InvalidDataException("A Mega-CD disc needs a first data track and at most 99 tracks.");
        _driveTracks = new CdTrack[_tracks.Length];
        _bigEndianAudio = image.AudioBigEndian;
        for (int i = 0; i < _tracks.Length; i++)
        {
            IEmulationOpticalTrack track = _tracks[i];
            int start = checked((int)track.FirstSector);
            int end = checked(start + (int)track.SectorCount);
            int type = track.IsAudio ? 0 : track.IsMode2 ? 2 : 1;
            _driveTracks[i] = new(start,end,type,track.LoopMode,track.LoopOffset);
        }
        LeadOutLba = checked(_driveTracks[^1].EndLba + (int)_tracks[^1].PostgapSectors);
        int maximumSector = _tracks.Max(track => track.StoredSectorSize);
        _dataSector = new byte[maximumSector]; _audioSector = new byte[maximumSector];
    }

    public static async Task<MediaEngineDisc> OpenAsync(string path, CancellationToken cancellation, bool precache = false)
    {
        IEmulationOpticalDisc image = await EmulationSdk.MediaProcessing.OpenOpticalDiscAsync(path,cancellation,includeCompanionAudio:true).ConfigureAwait(false);
        bool transferred = false;
        try
        {
            if (precache) await image.PrecacheAsync(cancellation).ConfigureAwait(false);
            MediaEngineDisc disc = new(image, cancellation); transferred = true; return disc;
        }
        finally { if (!transferred) image.Dispose(); }
    }
    public void ReadHeader(Span<byte> destination)
    {
        CheckAlive();
        if (destination.Length > 2048) throw new ArgumentException("The disc header exceeds a user-data sector.", nameof(destination));
        _image.ReadUserSectorAsync(0, 0, _logicalSector.AsMemory(0, 2048), _cancellation).GetAwaiter().GetResult();
        _logicalSector.AsSpan(0, destination.Length).CopyTo(destination);
    }
    public void ReadData(int lba, Span<byte> destination, Span<byte> subheader)
    {
        CheckAlive(); int index = FindTrack(lba);
        if (index < 0 || _tracks[index].IsAudio) { destination.Clear(); subheader.Clear(); return; }
        IEmulationOpticalTrack track = _tracks[index];
        long relative = lba - _driveTracks[index].StartLba;
        if (track.IsMode2 && subheader.IsEmpty && destination.Length is 2048 or 2324)
        {
            _image.ReadUserSectorAsync(index, relative, _logicalSector.AsMemory(0, destination.Length), _cancellation).GetAwaiter().GetResult();
            _logicalSector.AsSpan(0, destination.Length).CopyTo(destination); return;
        }
        if (!track.IsMode2 || subheader.IsEmpty) ReadSector(index, relative, _dataSector, audio: false);
        int offset = track.UserDataOffset;
        int available = track.UserDataLength;
        byte[] source = _dataSector;
        if (!subheader.IsEmpty)
        {
            if (track.IsMode2)
            {
                if (_rawTrack != index || _rawIndex != relative)
                {
                    _image.ReadRawSectorAsync(index, relative, checked((uint)(lba + 150)), _rawSector, _cancellation).GetAwaiter().GetResult();
                    _rawTrack = index; _rawIndex = relative;
                }
                _rawSector.AsSpan(16, subheader.Length).CopyTo(subheader);
                source = _rawSector; offset = 24; available = 2328;
            }
            else subheader.Clear();
        }
        int count = Math.Min(destination.Length, available);
        source.AsSpan(offset, count).CopyTo(destination); destination[count..].Clear();
    }
    public int ReadAudio(int trackIndex, long sampleFrame, Span<short> destination)
    {
        CheckAlive();
        if ((destination.Length & 1) != 0) throw new ArgumentException("Stereo samples are required.", nameof(destination));
        if ((uint)trackIndex >= _tracks.Length || !_tracks[trackIndex].IsAudio) { destination.Clear(); return 0; }
        IEmulationOpticalTrack track = _tracks[trackIndex];
        int completed = 0, requested = destination.Length / 2;
        while (completed < requested)
        {
            _cancellation.ThrowIfCancellationRequested();
            long frame = sampleFrame + completed;
            long sector = Math.DivRem(frame, 588, out long inSector);
            if (inSector < 0) { sector--; inSector += 588; }
            int count = Math.Min(requested - completed, 588 - (int)inSector);
            Span<short> samples = destination.Slice(completed * 2, count * 2);
            if (sector < -track.StoredPregapSectors || sector >= track.SectorCount)
                samples.Clear();
            else
            {
                ReadSector(trackIndex,sector,_audioSector,audio: true);
                int offset = checked(track.UserDataOffset + (int)inSector * 4);
                for (int i = 0; i < samples.Length; i++)
                {
                    ReadOnlySpan<byte> value = _audioSector.AsSpan(offset + i * 2,2);
                    samples[i] = _bigEndianAudio ? BinaryPrimitives.ReadInt16BigEndian(value) : BinaryPrimitives.ReadInt16LittleEndian(value);
                }
            }
            completed += count;
        }
        return completed;
    }
    public void ReadSubchannel(int lba, Span<byte> destination)
    {
        CheckAlive(); destination.Clear();
        int index = FindTrack(lba); if (index < 0) return;
        long relative = lba - _driveTracks[index].StartLba;
        if (relative < 0) return;
        byte[]? data = _image.ReadSubchannelAsync(index,relative,_cancellation).GetAwaiter().GetResult();
        if (data is not null) data.AsSpan(0,Math.Min(data.Length,destination.Length)).CopyTo(destination);
    }
    private void ReadSector(int track, long index, byte[] buffer, bool audio)
    {
        if (audio ? _audioTrack == track && _audioIndex == index : _dataTrack == track && _dataIndex == index) return;
        IEmulationOpticalTrack descriptor = _tracks[track];
        _image.ReadStoredSectorAsync(track,index,buffer.AsMemory(0,descriptor.StoredSectorSize),_cancellation).GetAwaiter().GetResult();
        if (audio) { _audioTrack = track; _audioIndex = index; } else { _dataTrack = track; _dataIndex = index; }
    }
    private int FindTrack(int lba)
    {
        for (int i = _driveTracks.Length - 1; i >= 0; i--)
            if (lba >= _driveTracks[i].StartLba && lba < _driveTracks[i].EndLba) return i;
        return -1;
    }
    private void CheckAlive() { ObjectDisposedException.ThrowIf(_disposed,this); _cancellation.ThrowIfCancellationRequested(); }
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true; _image.Dispose();
    }
}
