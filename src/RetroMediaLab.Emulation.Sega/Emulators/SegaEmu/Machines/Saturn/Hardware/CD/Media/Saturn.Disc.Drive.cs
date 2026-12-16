using System.IO;
using RetroMediaLab.Emulation.Interfaces;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Media;

/// <summary>Connects the Saturn drive callbacks to the SDK's decoded optical media.</summary>
internal sealed class SaturnDiscDrive
{
    private IEmulationOpticalDisc? _disc;
    private long[] _starts = [];
    private readonly uint[] _toc = new uint[102];
    private readonly SaturnCdInterface.Toc10Entry[] _toc10 = new SaturnCdInterface.Toc10Entry[102];
    private int _toc10Count;
    private readonly byte[] _subchannel = new byte[96];
    private readonly byte[] _frame = new byte[2448];
    public SaturnCdInterface Media { get; }
    public SaturnDiscDrive()
    {
        Media = new SaturnCdInterface(SaturnCdInterface.Iso, "MediaEngine optical drive", Initialize, Deinitialize,
            () => _disc is null ? 2 : 0, ReadToc, ReadToc10, ReadSector, _ => { }) { ReadSubchannelFad = ReadSubchannel };
    }
    public static SaturnCdInterface Empty { get; } = new(SaturnCdInterface.Dummy, "Empty CD drive", _ => 0,
        () => { }, () => 2, _ => 0, _ => 0, EmptyRead, _ => { });
    private static int EmptyRead(uint fad, Span<byte> destination)
    {
        if (destination.Length is not (2352 or 2448))
            return 0;
        destination.Clear();
        return 1;
    }
    private int Initialize(string? path)
    {
        Deinitialize();
        if (string.IsNullOrEmpty(path)) return 0;
        IEmulationOpticalDisc? next = null;
        try
        {
            next = EmulationSdk.MediaProcessing.OpenOpticalDiscAsync(path).GetAwaiter().GetResult();
            if (next.MediaProfile is "DVD" or "Dreamcast GD-ROM" || next.Tracks.Count is < 1 or > 99)
                throw new NotSupportedException("The Saturn drive requires a CD profile.");
            if (next.Tracks.Any(track => track.StoredSectorSize is not (2048 or 2324 or 2336 or 2352 or 2368 or 2448)))
                throw new NotSupportedException("Unsupported CD sector layout.");
            _starts = new long[next.Tracks.Count];
            for (int i = 0; i < _starts.Length; i++)
                _starts[i] = checked(next.Tracks[i].FirstSector + 150);
            _disc = next; next = null;
            BuildToc(); return 0;
        }
        catch (Exception error) when (error is IOException or NotSupportedException or ArgumentException or AggregateException)
        { Deinitialize(); return -1; }
        finally { next?.Dispose(); }
    }
    private void Deinitialize()
    {
        var previous = _disc;
        _disc = null;
        _starts = [];
        Array.Fill(_toc, uint.MaxValue);
        Array.Clear(_toc10);
        _toc10Count = 0;
        previous?.Dispose();
    }
    private void BuildToc()
    {
        var tracks = _disc!.Tracks;
        Array.Fill(_toc, uint.MaxValue); Array.Clear(_toc10);
        var session = tracks.Select((track, i) => (track, i)).Where(item => item.track.SessionNumber == tracks[0].SessionNumber).ToArray();
        for (int i = 0; i < tracks.Count; i++)
            _toc[tracks[i].TrackNumber - 1] = ((uint)tracks[i].ControlAddress << 24) | checked((uint)_starts[i]);
        var first = session[0]; var last = session[^1];
        byte discType = session.Any(item => item.track.IsMode2) ? (byte)0x20 : (byte)0;
        uint leadout = checked((uint)(_starts[last.i] + last.track.SectorCount + last.track.PostgapSectors));
        _toc[99] = ((uint)first.track.ControlAddress << 24) | ((uint)first.track.TrackNumber << 16) | ((uint)discType << 8);
        _toc[100] = ((uint)last.track.ControlAddress << 24) | ((uint)last.track.TrackNumber << 16);
        _toc[101] = ((uint)last.track.ControlAddress << 24) | leadout;
        for (int i = 0; i < session.Length; i++)
        {
            var item = session[i];
            _toc10[3 + i] = new() { ControlAddress = item.track.ControlAddress, Point = (byte)item.track.TrackNumber, Second = 2 };
            SetMsf(checked((uint)_starts[item.i]), ref _toc10[3 + i]);
        }
        _toc10[0] = new() { ControlAddress = first.track.ControlAddress, Point = 0xA0, Second = 2, PointMinute = (byte)first.track.TrackNumber, PointSecond = discType };
        _toc10[1] = new() { ControlAddress = last.track.ControlAddress, Point = 0xA1, Second = 2, PointMinute = (byte)last.track.TrackNumber };
        _toc10[2] = new() { ControlAddress = last.track.ControlAddress, Point = 0xA2, Second = 2 };
        SetMsf(leadout, ref _toc10[2]); _toc10Count = session.Length + 3;
    }
    private static void SetMsf(uint fad, ref SaturnCdInterface.Toc10Entry entry)
    { entry.PointMinute = (byte)(fad / 4500); entry.PointSecond = (byte)(fad / 75 % 60); entry.PointFrame = (byte)(fad % 75); }
    private int ReadToc(Span<uint> destination)
    {
        if (_disc is null || destination.Length < _toc.Length)
            return 0;
        _toc.CopyTo(destination);
        return 408;
    }
    private int ReadToc10(Span<SaturnCdInterface.Toc10Entry> destination)
    {
        if (_disc is null || destination.Length < _toc10Count)
            return 0;
        _toc10.AsSpan(0, _toc10Count).CopyTo(destination);
        return _toc10Count;
    }
    private int ReadSector(uint fad, Span<byte> destination)
    {
        if (_disc is null ||
            destination.Length is not (2352 or 2448))
        {
            return 0;
        }

        int index = FindTrack(fad);
        long relative = fad - _starts[index];

        try
        {
            _disc.ReadRawSectorAsync(
                index,
                relative,
                fad,
                _frame.AsMemory(0, destination.Length))
                .GetAwaiter().GetResult();

            _frame.AsSpan(0, destination.Length)
                .CopyTo(destination);

            return 1;
        }
        catch (IOException)
        {
            destination.Clear();
            return 0;
        }
    }
    private int FindTrack(uint fad)
    {
        IEmulationOpticalDisc disc = _disc!;
        int index = 0;
        for (int i = 1; i < _starts.Length; i++)
        {
            long first = _starts[i] - disc.Tracks[i].StoredPregapSectors - disc.Tracks[i].PregapSectors;
            if (fad >= first) index = i;
        }
        return index;
    }
    private int ReadSubchannel(
        uint fad,
        Span<byte> destination)
    {
        if (_disc is null ||
            destination.Length != _subchannel.Length)
        {
            return 0;
        }

        int index = FindTrack(fad);

        try
        {
            _disc.ReadFrameSubchannelAsync(
                index,
                fad - _starts[index],
                fad,
                _subchannel)
                .GetAwaiter().GetResult();

            _subchannel.CopyTo(destination);

            return 1;
        }
        catch (IOException)
        {
            destination.Clear();
            return 0;
        }
    }
}
