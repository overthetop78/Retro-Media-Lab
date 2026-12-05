using System.Buffers;
using System.IO;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Dreamcast.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.GdRom;

public readonly record struct GdRomMediaTrack(int Session, int Number, uint StartFad, uint EndFadExclusive, bool IsAudio)
{
    internal byte Control => IsAudio ? (byte)0 : (byte)4;
}

public static unsafe class GdRomMedia
{
    private const uint GdRomEndFad = 549300;
    private const int DataSectorSize = 2048;
    private const int RawSectorSize = 2352;

    internal sealed record MountedDisc(
        object Owner, GdRomMediaTrack[] Tracks,
        Func<int, Memory<byte>, bool> ReadData,
        Func<int, Memory<byte>, bool> ReadAudio,
        Func<int, Memory<byte>, bool> ReadRaw,
        Func<int, byte[]?>? ReadSubchannel);

    private static MountedDisc? _disc;
    private static int _nullDriveDiscType = (int)GdRomDiscType.NoDisk;
    private static readonly byte[] Subchannel = new byte[96];
    private static int _swapSchedulerId = -1;

    public static void ReadAudioSample(out int left, out int right) => GdRomInterface.ReadCddaSample(out left, out right);
    public static void ResetAudioSamples() => GdRomInterface.ResetAudioSamples();
    public static void SerializeAudioSamples(BinaryWriter writer) => GdRomInterface.SerializeAudioSamples(writer);
    public static void DeserializeAudioSamples(BinaryReader reader) => GdRomInterface.DeserializeAudioSamples(reader);

    public static void Mount(
        object owner, IReadOnlyList<GdRomMediaTrack> tracks,
        Func<int, Memory<byte>, bool> readData, Func<int, Memory<byte>, bool> readAudio,
        Func<int, Memory<byte>, bool> readRaw) => Mount(owner, tracks, readData, readAudio, readRaw, null);

    public static void Mount(
        object owner, IReadOnlyList<GdRomMediaTrack> tracks,
        Func<int, Memory<byte>, bool> readData, Func<int, Memory<byte>, bool> readAudio,
        Func<int, Memory<byte>, bool> readRaw, Func<int, byte[]?>? readSubchannel)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(tracks);
        ArgumentNullException.ThrowIfNull(readData);
        ArgumentNullException.ThrowIfNull(readAudio);
        ArgumentNullException.ThrowIfNull(readRaw);

        GdRomMediaTrack[] ordered = tracks.OrderBy(track => track.Number).ToArray();
        CancelDiscSwap();
        Volatile.Write(ref _nullDriveDiscType, (int)GdRomDiscType.NoDisk);
        Volatile.Write(ref _disc, new MountedDisc(owner, ordered, readData, readAudio, readRaw, readSubchannel));
        GdRomInterface.SetDisc();
    }

    public static void Unmount(object owner)
    {
        MountedDisc? mounted = Volatile.Read(ref _disc);
        if (mounted is null || !ReferenceEquals(mounted.Owner, owner))
            return;
        if (ReferenceEquals(Interlocked.CompareExchange(ref _disc, null, mounted), mounted))
            GdRomInterface.SetDisc();
    }

    public static void SetLidOpen(bool open)
    {
        CancelDiscSwap();
        Volatile.Write(ref _nullDriveDiscType, (int)(open ? GdRomDiscType.Open : GdRomDiscType.NoDisk));
        GdRomInterface.SetDisc();
    }

    internal static void TermDrive()
    {
        CancelDiscSwap();
        Interlocked.Exchange(ref _disc, null);
        Volatile.Write(ref _nullDriveDiscType, (int)GdRomDiscType.NoDisk);
    }

    public static void Init() =>
        _swapSchedulerId = Sh4DreamcastRuntime.Scheduler.Register(0, FinishDiscSwap);

    public static void Term()
    {
        TermDrive();
        Sh4DreamcastRuntime.Scheduler.Unregister(_swapSchedulerId);
        _swapSchedulerId = -1;
    }

    public static void BeginDiscSwap()
    {
        GdRomInterface.SetDiscSwapBusy();
        Sh4DreamcastRuntime.Scheduler.Request(_swapSchedulerId, Sh4Scheduler.MainClock);
    }

    private static void CancelDiscSwap()
    {
        if (_swapSchedulerId >= 0)
            Sh4DreamcastRuntime.Scheduler.Request(_swapSchedulerId, -1);
    }

    private static int FinishDiscSwap(int tag, int cycles, int jitter, nint argument)
    {
        GdRomInterface.SenseAsc = IsLoaded() ? 0x28 : 0x29;
        GdRomInterface.SenseAscq = 0;
        GdRomInterface.SenseKey = 6;
        GdRomInterface.SetDisc();
        return 0;
    }

    internal static MountedDisc? CurrentDisc => Volatile.Read(ref _disc);

    public static DiscReader? GetMountedDisc()
    {
        MountedDisc? disc = CurrentDisc;
        return disc is null ? null : new DiscReader(disc, GetDiscType());
    }

    public sealed class DiscReader
    {
        private readonly MountedDisc _disc;

        internal DiscReader(MountedDisc disc, GdRomDiscType type)
        {
            _disc = disc;
            BaseFad = GetBaseFad(disc, type);
            IsGdRom = type == GdRomDiscType.GdRom;
        }

        public uint BaseFad { get; }
        public bool IsGdRom { get; }

        public uint ReadSectors(byte* destination, uint fad, uint count, uint sectorSize) =>
            ReadSector(_disc, destination, fad, count, sectorSize);
    }

    public static bool IsLoaded() => CurrentDisc is not null;

    public static GdRomDiscType GetDiscType() =>
        CurrentDisc is not null && (_swapSchedulerId < 0 || !Sh4DreamcastRuntime.Scheduler.IsScheduled(_swapSchedulerId))
            ? GdRomDiscType.GdRom
            : (GdRomDiscType)Volatile.Read(ref _nullDriveDiscType);

    public static void Serialize(BinaryWriter writer)
    {
        writer.Write(Volatile.Read(ref _nullDriveDiscType));
        writer.Write(Subchannel);
        Sh4DreamcastRuntime.Scheduler.Serialize(writer, _swapSchedulerId);
    }

    public static void Deserialize(BinaryReader reader, bool hasSwapTimer)
    {
        Volatile.Write(ref _nullDriveDiscType, reader.ReadInt32());
        reader.BaseStream.ReadExactly(Subchannel);
        if (hasSwapTimer)
            Sh4DreamcastRuntime.Scheduler.Deserialize(reader, _swapSchedulerId);
        else
            CancelDiscSwap();
    }

    internal static uint GetBaseFad(MountedDisc disc, GdRomDiscType type)
    {
        if (type == GdRomDiscType.GdRom)
            return 45150;

        int lastSession = disc.Tracks.Max(track => track.Session);
        return disc.Tracks.First(track => track.Session == lastSession).StartFad;
    }

    public static uint ReadSector(byte* destination, uint fad, uint count, uint sectorSize, bool stopOnMiss = false) =>
        ReadSector(CurrentDisc, destination, fad, count, sectorSize, stopOnMiss);

    internal static uint ReadSector(
        MountedDisc? disc, byte* destination, uint fad, uint count, uint sectorSize, bool stopOnMiss = false) =>
        ReadSectors(disc, destination, default, false, fad, count, sectorSize, stopOnMiss);

    internal static uint ReadSector(Memory<byte> destination, uint fad, uint count, uint sectorSize)
    {
        if ((ulong)count * sectorSize > (ulong)destination.Length)
            throw new ArgumentOutOfRangeException(nameof(count));

        return ReadSectors(CurrentDisc, null, destination, true, fad, count, sectorSize, false);
    }

    private static uint ReadSectors(MountedDisc? disc, byte* pointer, Memory<byte> managed, bool useManaged,
        uint fad, uint count, uint sectorSize, bool stopOnMiss)
    {
        int size = checked((int)sectorSize);
        if (disc is null)
        {
            if (stopOnMiss)
                return 0;
            if (useManaged)
                managed.Span[..checked((int)((ulong)count * sectorSize))].Clear();
            else
                NativeMemory.Clear(pointer, (nuint)count * sectorSize);
            return count;
        }

        bool direct = useManaged && size is DataSectorSize or RawSectorSize;
        byte[]? scratch = direct ? null : ArrayPool<byte>.Shared.Rent(RawSectorSize);
        try
        {
            for (uint i = 0; i < count; i++, fad++)
            {
                if (stopOnMiss && fad >= GdRomEndFad)
                    return i;

                Memory<byte> target = useManaged ? managed.Slice(checked((int)((ulong)i * sectorSize)), size) : default;
                Span<byte> output = useManaged ? target.Span : new Span<byte>(pointer, size);
                Memory<byte> transfer = direct ? target : scratch!.AsMemory(0, RawSectorSize);
                if (!TryReadSector(disc, fad, size, transfer))
                {
                    output.Clear();
                    Array.Clear(Subchannel);
                }
                else
                {
                    if (!direct)
                    {
                        int offset = size == 2340 ? RawSectorSize - size : 0;
                        transfer.Span.Slice(offset, size).CopyTo(output);
                    }
                    if (disc.ReadSubchannel?.Invoke((int)fad) is { Length: 96 } subchannel)
                        subchannel.CopyTo(Subchannel, 0);
                    else
                        Array.Clear(Subchannel);
                }
                if (!useManaged)
                    pointer += size;
            }
            return count;
        }
        finally
        {
            if (scratch is not null)
                ArrayPool<byte>.Shared.Return(scratch);
        }
    }

    private static bool TryReadSector(MountedDisc disc, uint fad, int size, Memory<byte> transfer)
    {
        GdRomMediaTrack? track = null;
        for (int i = disc.Tracks.Length - 1; i >= 0; i--)
        {
            GdRomMediaTrack candidate = disc.Tracks[i];
            if (fad >= candidate.StartFad && fad < candidate.EndFadExclusive)
            {
                track = candidate;
                break;
            }
        }
        if (track is null || fad > int.MaxValue)
            return false;

        int address = (int)fad;
        if (size == DataSectorSize)
            return !track.Value.IsAudio && disc.ReadData(address, transfer[..DataSectorSize]);
        if (size is not (RawSectorSize or 2340))
            return false;

        bool read = track.Value.IsAudio
            ? disc.ReadAudio(address, transfer[..RawSectorSize])
            : disc.ReadRaw(address, transfer[..RawSectorSize]);
        if (read)
            return true;
        if (size != RawSectorSize || track.Value.IsAudio || !disc.ReadData(address, transfer[..DataSectorSize]))
            return false;

        transfer.Span[DataSectorSize..RawSectorSize].Clear();
        return true;
    }

    public static void GetToc(uint* toc, int area)
    {
        Span<uint> entries = new(toc, 102);
        entries.Fill(uint.MaxValue);
        MountedDisc? disc = Volatile.Read(ref _disc);
        if (disc is null)
            return;

        int first = area == 1 ? 3 : 1;
        int last = area == 1 ? disc.Tracks.Length : 2;
        if (first > last || last > disc.Tracks.Length || last > 99)
            return;
        GdRomMediaTrack initial = disc.Tracks[first - 1];
        GdRomMediaTrack final = disc.Tracks[last - 1];
        entries[99] = TrackInfo(initial.Control, (uint)first << 16);
        entries[100] = TrackInfo(final.Control, (uint)last << 16);
        entries[101] = TrackInfo(4, area == 1 ? GdRomEndFad : final.EndFadExclusive);
        for (int i = first - 1; i < last; i++)
            entries[i] = TrackInfo(disc.Tracks[i].Control, disc.Tracks[i].StartFad);
    }

    private static uint TrackInfo(byte control, uint fad) =>
        (uint)((control << 4) | 1) | ((fad >> 8) & 0xff00u) | ((fad << 8) & 0xff0000u) | (fad << 24);

    internal static void GetSessionInfo(byte* info, uint session)
    {
        MountedDisc? disc = Volatile.Read(ref _disc);
        if (disc is null)
            return;

        info[0] = 2;
        info[1] = 0;
        byte track = 0;
        uint fad = 0;
        if (session == 0)
        {
            track = 2;
            fad = GdRomEndFad;
        }
        else
        {
            foreach (GdRomMediaTrack entry in disc.Tracks)
            {
                if (entry.Session == session)
                {
                    track = (byte)entry.Number;
                    fad = entry.StartFad;
                    break;
                }
            }
        }
        info[2] = track;
        info[3] = (byte)(fad >> 16);
        info[4] = (byte)(fad >> 8);
        info[5] = (byte)fad;
    }

    internal static bool ContainsSectorRange(uint fad, uint count)
    {
        MountedDisc? disc = CurrentDisc;
        if (disc is null)
            return false;
        if (count == 0)
            return true;
        ulong endExclusive = (ulong)fad + count;
        foreach (GdRomMediaTrack track in disc.Tracks)
        {
            if (track.StartFad > fad)
                return false;
            if (track.EndFadExclusive <= fad)
                continue;
            fad = track.EndFadExclusive;
            if (fad >= endExclusive)
                return true;
        }
        return false;
    }

    public static uint GetTrackNumber(uint fad, out uint elapsed)
    {
        MountedDisc? disc = Volatile.Read(ref _disc);
        if (disc is not null)
        {
            foreach (GdRomMediaTrack track in disc.Tracks)
            {
                if (fad >= track.StartFad && fad < track.EndFadExclusive)
                {
                    elapsed = fad - track.StartFad;
                    return (uint)track.Number;
                }
            }
        }
        elapsed = 0;
        return 0xaa;
    }

    public static bool GetTrack(uint trackNumber, ref uint startFad, ref uint endFad)
    {
        MountedDisc? disc = CurrentDisc;
        if (trackNumber == 0 || disc is null || trackNumber > disc.Tracks.Length)
            return false;

        GdRomMediaTrack track = disc.Tracks[(int)trackNumber - 1];
        startFad = track.StartFad;
        endFad = track.EndFadExclusive != 0
            ? track.EndFadExclusive - 1
            : (trackNumber == disc.Tracks.Length ? GdRomEndFad : disc.Tracks[(int)trackNumber].StartFad) - 1;
        return true;
    }

    public static void GetTrackAdrAndControl(uint trackNumber, out byte adr, out byte control)
    {
        MountedDisc? disc = Volatile.Read(ref _disc);
        if (disc is null || trackNumber == 0 || trackNumber > disc.Tracks.Length)
        {
            adr = control = 0;
            return;
        }

        GdRomMediaTrack track = disc.Tracks[(int)trackNumber - 1];
        adr = 1;
        control = track.Control;
    }
}
