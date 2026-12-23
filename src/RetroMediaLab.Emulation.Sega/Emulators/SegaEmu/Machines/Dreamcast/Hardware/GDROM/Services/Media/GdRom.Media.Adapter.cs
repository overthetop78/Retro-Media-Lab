using System.Runtime.CompilerServices;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRomMediaConstants;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
public sealed unsafe partial class GdRomMedia
{
    private readonly GdRom _drive;
    internal GdRomMedia(GdRom drive) => _drive = drive;
    internal sealed record MountedDisc(object Owner, GdRomMediaTrack[] Tracks, Func<int, Memory<byte>, bool> ReadData, Func<int, Memory<byte>, bool> ReadAudio, Func<int, Memory<byte>, bool> ReadRaw, Func<int, byte[]?>? ReadSubchannel, GdRomDiscType DiscType, uint LeadOutFad, int SessionCount)
    {
        private readonly TrackLookup _trackLookup = new(Tracks);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal int FindTrackIndex(uint fad) => _trackLookup.Find(fad);
    }
    private MountedDisc? _disc;
    private int _nullDriveDiscType = (int)GdRomDiscType.NoDisk;
    private readonly byte[] Subchannel = new byte[GdRomMediaConstants.SubchannelSize];
    private int _swapSchedulerId = -1;
    internal MountedDisc? CurrentDisc => Volatile.Read(ref _disc);

    public DiscReader? GetMountedDisc()
    {
        MountedDisc? disc = CurrentDisc;
        return disc is null ? null : new DiscReader(this, disc, GetDiscType());
    }

    public sealed class DiscReader
    {
        private readonly MountedDisc _disc;
        private readonly GdRomMedia _media;
        internal DiscReader(GdRomMedia media, MountedDisc disc, GdRomDiscType type)
        {
            _disc = disc;
            _media = media;
            BaseFad = media.GetBaseFad(disc, type);
            IsGdRom = type == GdRomDiscType.GdRom;
        }

        public uint BaseFad { get; }
        public bool IsGdRom { get; }

        public uint ReadSectors(byte* destination, uint fad, uint count, uint sectorSize, bool stopOnMiss = false) =>
            _media.ReadSector(_disc, destination, fad, count, sectorSize, stopOnMiss);
    }

    public bool IsLoaded() => CurrentDisc is not null;
    public GdRomDiscType GetDiscType()
    {
        MountedDisc? disc = CurrentDisc;
        if (disc is not null && (_swapSchedulerId < 0 || !_drive.Bus.IsEventScheduled(_swapSchedulerId)))
        {
            return disc.DiscType;
        }

        return (GdRomDiscType)Volatile.Read(ref _nullDriveDiscType);
    }
}
