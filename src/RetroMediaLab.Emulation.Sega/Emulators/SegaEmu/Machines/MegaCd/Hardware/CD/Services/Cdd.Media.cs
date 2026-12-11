using RetroMediaLab.Chips.Audio.Common.Resampling;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.CD;
public sealed partial class Cdd : IDisposable
{
    public void Mount(ICdDriveMedia media)
    {
        ArgumentNullException.ThrowIfNull(media);

        IReadOnlyList<CdTrack> tracks = media.Tracks;
        int count = tracks.Count;

        if (count is < 1 or > 99)
        {
            throw new ArgumentException(
                "A disc needs 1 to 99 tracks.",
                nameof(media));
        }

        int previousEnd = int.MinValue;

        for (int i = 0; i < count; i++)
        {
            CdTrack track = tracks[i];

            if (track.EndLba <= track.StartLba ||
                track.StartLba < previousEnd ||
                track.Type is < 0 or > 2)
            {
                throw new ArgumentException(
                    $"Invalid CD track {i + 1}.",
                    nameof(media));
            }

            previousEnd = track.EndLba;
        }

        if (media.LeadOutLba < previousEnd)
        {
            throw new ArgumentException(
                "Invalid CD lead-out.",
                nameof(media));
        }

        Unload();

        for (int i = 0; i < count; i++)
        {
            CdTrack source = tracks[i];
            track_t target = cdd.toc.tracks[i];

            target.start = source.StartLba;
            target.end = source.EndLba;
            target.type = source.Type;
            target.loopEnabled = source.LoopMode;
            target.loopOffset = source.LoopOffset;
        }

        cdd.toc.last = count;
        cdd.toc.end = media.LeadOutLba;

        cdd.toc.tracks[count].start =
            media.LeadOutLba;

        cdd.loaded = 1;

        _media = media;

        SeekAudio(0, 0);

        Reset();
    }

    public void Unload()
    {
        // The media is borrowed: its owner closes readers and data sources after detaching it.
        _media = null;
        cdd.loaded = 0;
        cdd.toc.last = cdd.toc.end = 0;
        foreach (track_t track in cdd.toc.tracks)
            track.offset = track.start = track.end = track.type = track.loopEnabled = track.loopOffset = 0;
        _audioSamplePosition = 0;
        _subchannelLba = 0;
        Reset();
        _output.Clear();
    }

    public void ReadData(Span<byte> destination, Span<byte> subheader)
    {
        _cancellation.ThrowIfCancellationRequested();
        if (cdd.index >= cdd.toc.last || cdd.toc.tracks[cdd.index].type == 0 || cdd.lba < 0)
            return;
        _media?.ReadData(cdd.lba, destination, subheader);
    }

    public bool ReadRaw(Memory<byte> destination)
    {
        _cancellation.ThrowIfCancellationRequested();
        if (_media is null || cdd.index >= cdd.toc.last
            || cdd.toc.tracks[cdd.index].type == 0 || cdd.lba < -MegaCdCdcConstants.OpticalLeadInSectors)
            return false;
        _media.ReadRaw(cdd.index, cdd.lba, destination);
        return true;
    }

    public void SeekAudio(int track, int lba) => _audioSamplePosition = (lba - cdd.toc.tracks[Math.Clamp(track, 0, 99)].start) * 588L;
    private void cdd_seek_audio(int track, int lba) => SeekAudio(track, lba);
}
