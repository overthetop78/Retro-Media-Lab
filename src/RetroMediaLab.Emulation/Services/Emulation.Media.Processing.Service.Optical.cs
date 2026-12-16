using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.MediaEngine.Images.Reading.Optical;

namespace RetroMediaLab.Emulation.Services;

internal sealed partial class EmulationMediaProcessingService
{
    public bool TryDecodeOpticalSubchannelQ(
        ReadOnlySpan<byte> subchannels,
        Span<byte> packet)
    {
        return OpticalSubchannelQ.TryDecode(
            subchannels,
            packet);
    }

    public async Task<IEmulationOpticalDisc> OpenOpticalDiscAsync(string path, CancellationToken cancellationToken = default, bool includeCompanionAudio = false)
    {
        OpticalDiscSession session = await OpticalDiscSession.OpenAsync(path, cancellationToken, includeCompanionAudio).ConfigureAwait(false);
        bool transferred = false;
        try
        {
            var disc = new OpticalDisc(session);
            transferred = true;
            return disc;
        }
        finally
        {
            if (!transferred) session.Dispose();
        }
    }

    private sealed class OpticalTrack(OpticalDiscTrack track) : IEmulationOpticalTrack
    {
        public int TrackNumber => track.TrackNumber;
        public int SessionNumber => track.SessionNumber;
        public long FirstSector => track.FirstSector;
        public long SectorCount => track.SectorCount;
        public int StoredSectorSize => track.StoredSectorSize;
        public int UserDataOffset => track.UserDataOffset;
        public int UserDataLength => track.UserDataLength;
        public long PregapSectors => track.PregapSectors;
        public long PostgapSectors => track.PostgapSectors;
        public long StoredPregapSectors => track.StoredPregapSectors;
        public bool HasSubchannels => track.HasSubchannels;
        public int LoopMode => track.LoopMode;
        public int LoopOffset => track.LoopOffset;
        public byte ControlAddress => track.ControlAddress;
        public IReadOnlyList<(int Number, long RelativeSector)> Indexes { get; } = track.Indexes.Select(index => (index.Number, index.RelativeSector)).ToArray();
        public bool IsAudio => track.IsAudio;
        public bool IsMode2 => track.Mode is OpticalTrackMode.Mode2Raw2352 or OpticalTrackMode.Mode2Data2336
            or OpticalTrackMode.Mode2Form1Data2048 or OpticalTrackMode.Mode2Form2Data2324 or OpticalTrackMode.Mode2FormMixData2336;
    }

    private sealed class OpticalDisc(OpticalDiscSession session) : IEmulationOpticalDisc
    {
        public EmulationOpticalSubchannelProvenance
            GetFrameSubchannelProvenance(
                int trackIndex,
                long relativeSector)
        {
            var provenance =
                session.GetFrameSubchannelProvenance(
                    trackIndex,
                    relativeSector);

            return new(
                (EmulationOpticalSubchannelChannels)
                    provenance.Recorded,

                (EmulationOpticalSubchannelChannels)
                    provenance.Reconstructed);
        }

        public int FindTrack(long lba) => session.FindTrack(lba);
        public void ReadDataSector(long lba, Span<byte> destination, Span<byte> subheader, CancellationToken cancellationToken = default)
            => session.ReadDataSector(lba, destination, subheader, cancellationToken);
        public int ReadAudio(int trackIndex, long sampleFrame, Span<short> destination, CancellationToken cancellationToken = default)
            => session.ReadAudio(trackIndex, sampleFrame, destination, cancellationToken);
        public void ReadSubchannel(long lba, Span<byte> destination, CancellationToken cancellationToken = default)
            => session.ReadSubchannel(lba, destination, cancellationToken);
        public IReadOnlyList<IEmulationOpticalTrack> Tracks { get; } = session.Tracks.Select(track => (IEmulationOpticalTrack)new OpticalTrack(track)).ToArray();
        public string? MediaProfile => session.MediaProfile;
        public string FormatId => session.FormatId;
        public bool IsBinCue => session.FormatId == OpticalImageFormatIds.BinCue;
        public bool AudioBigEndian => session.AudioBigEndian;
        public Task PrecacheAsync(CancellationToken cancellationToken = default) => session.PrecacheAsync(cancellationToken);
        public ValueTask ReadFrameSubchannelAsync(int trackIndex, long relativeSector, uint frameAddress, Memory<byte> destination, CancellationToken cancellationToken = default)
            => session.ReadFrameSubchannelAsync(trackIndex, relativeSector, frameAddress, destination, cancellationToken);
        public ValueTask ReadRawSectorAsync(int trackIndex, long relativeSector, uint frameAddress, Memory<byte> destination, CancellationToken cancellationToken = default)
            => session.ReadRawSectorAsync(trackIndex, relativeSector, frameAddress, destination, cancellationToken);
        public ValueTask ReadUserSectorAsync(int trackIndex, long relativeSector, Memory<byte> destination, CancellationToken cancellationToken = default)
            => session.ReadUserSectorAsync(trackIndex, relativeSector, destination, cancellationToken);
        public ValueTask ReadStoredSectorAsync(int trackIndex, long relativeSector, Memory<byte> destination, CancellationToken cancellationToken = default)
            => session.ReadStoredSectorAsync(trackIndex, relativeSector, destination, cancellationToken);
        public ValueTask<byte[]?> ReadSubchannelAsync(int trackIndex, long relativeSector, CancellationToken cancellationToken = default)
            => session.ReadInterleavedSubchannelAsync(trackIndex, relativeSector, cancellationToken);
        public void Dispose() => session.Dispose();
    }
}
