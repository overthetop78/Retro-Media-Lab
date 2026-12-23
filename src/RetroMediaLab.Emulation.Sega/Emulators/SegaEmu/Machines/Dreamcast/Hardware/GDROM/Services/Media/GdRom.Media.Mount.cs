using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRomMediaConstants;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
public sealed unsafe partial class GdRomMedia
{
    public void Mount(object owner, IReadOnlyList<GdRomMediaTrack> tracks, Func<int, Memory<byte>, bool> readData, Func<int, Memory<byte>, bool> readAudio, Func<int, Memory<byte>, bool> readRaw)
    {
        Mount(owner, tracks, readData, readAudio, readRaw, null, GdRomDiscType.GdRom);
    }

    public void Mount(object owner, IReadOnlyList<GdRomMediaTrack> tracks, Func<int, Memory<byte>, bool> readData, Func<int, Memory<byte>, bool> readAudio, Func<int, Memory<byte>, bool> readRaw, Func<int, byte[]?>? readSubchannel, GdRomDiscType discType = GdRomDiscType.GdRom)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(tracks);
        ArgumentNullException.ThrowIfNull(readData);
        ArgumentNullException.ThrowIfNull(readAudio);
        ArgumentNullException.ThrowIfNull(readRaw);
        GdRomMediaTrack[] ordered = tracks.OrderBy(track => track.Number).ToArray();
        if (ordered.Length == 0 || ordered.Length > MaximumTracks)
            throw new ArgumentException(GdRomDiagnostics.InvalidOpticalTrackCount, nameof(tracks));
        uint leadOut = discType == GdRomDiscType.GdRom ? HighDensityEndFad : ordered.Max(track => track.EndFadExclusive);
        int sessionCount = ordered.Max(track => track.Session);
        var mounted = new MountedDisc(owner, ordered, readData, readAudio, readRaw, readSubchannel, discType, leadOut, sessionCount);
        MountedDisc? previous = Volatile.Read(ref _disc);
        int previousEmptyType = Volatile.Read(ref _nullDriveDiscType);
        CancelDiscSwap();
        Volatile.Write(ref _nullDriveDiscType, (int)GdRomDiscType.NoDisk);
        Volatile.Write(ref _disc, mounted);
        try
        {
            _drive.SetDisc();
        }
        catch
        {
            Volatile.Write(ref _disc, previous);
            Volatile.Write(ref _nullDriveDiscType, previousEmptyType);
            throw;
        }
    }
}
