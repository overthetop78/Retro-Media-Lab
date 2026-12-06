using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;
using System.Globalization;
using System.IO;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Enums;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Media;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Boards;

internal abstract partial class SegaBoard
{
    IReadOnlyList<Yx5200MediaDevice> IYx5200MediaProvider.AvailableDevices
        => Directory.Exists(Yx5200MediaDirectory(Yx5200MediaKind.Index, 0)) ? [Yx5200MediaDevice.Sd] : [];

    ushort? IYx5200MediaProvider.FirmwareVersion => null;

    private string Yx5200MediaDirectory(Yx5200MediaKind kind, ushort folder)
    {
        string root = Path.GetDirectoryName(_mediaPath) ?? "";
        return kind switch
        {
            Yx5200MediaKind.Folder => Path.Combine(root, folder.ToString("D2", CultureInfo.InvariantCulture)),
            Yx5200MediaKind.Mp3 => Path.Combine(root, "MP3"),
            Yx5200MediaKind.Advertisement => Path.Combine(root, "ADVERT"),
            _ => root
        };
    }

    private static bool IsYx5200AudioFile(string filename)
        => Path.GetExtension(filename).Equals(".mp3", StringComparison.OrdinalIgnoreCase)
            || Path.GetExtension(filename).Equals(".wav", StringComparison.OrdinalIgnoreCase);

    private static bool TryYx5200TrackNumber(string filename, out ushort index)
    {
        ReadOnlySpan<char> name = Path.GetFileNameWithoutExtension(filename);
        int digits = 0;
        while (digits < name.Length && name[digits] is >= '0' and <= '9') digits++;
        return ushort.TryParse(name[..digits], NumberStyles.None, CultureInfo.InvariantCulture, out index) && index != 0;
    }

    IReadOnlyList<ushort> IYx5200MediaProvider.GetTracks(Yx5200MediaDevice device, Yx5200MediaKind kind, ushort folder)
    {
        if (device != Yx5200MediaDevice.Sd) return [];
        string directory = Yx5200MediaDirectory(kind, folder);
        if (!Directory.Exists(directory)) return [];
        var tracks = new SortedSet<ushort>();
        foreach (string filename in Directory.EnumerateFiles(directory))
        {
            if (IsYx5200AudioFile(filename) && TryYx5200TrackNumber(filename, out ushort index)
                && (kind != Yx5200MediaKind.Index || index <= 2999))
                tracks.Add(index);
        }
        // This virtual cartridge uses numbered files, preserving the original host convention.
        return tracks.ToArray();
    }

    bool IYx5200MediaProvider.OpenTrack(Yx5200MediaAddress address, CancellationToken cancellation, out IYx5200AudioPlayback? playback)
    {
        playback = null;
        cancellation.ThrowIfCancellationRequested();
        if (address.Device != Yx5200MediaDevice.Sd) return false;
        string directory = Yx5200MediaDirectory(address.Kind, address.Folder);
        if (!Directory.Exists(directory)) return false;
        string? selected = null;
        // Preserve priority of the pre-existing 1..4 digit exact MP3 names.
        for (int digits = 1; digits <= 4 && selected is null; digits++)
        {
            string filename = Path.Combine(directory, address.Index.ToString("D" + digits, CultureInfo.InvariantCulture) + ".mp3");
            if (File.Exists(filename)) selected = filename;
        }
        selected ??= Directory.EnumerateFiles(directory).Order(StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(filename => IsYx5200AudioFile(filename)
                && TryYx5200TrackNumber(filename, out ushort index) && index == address.Index);
        if (selected is null) return false;
        try
        {
            playback = MediaPcmPlayback.OpenAsync(selected, cancellation).GetAwaiter().GetResult();
            return true;
        }
        catch (Exception error) when (error is IOException or NotSupportedException or AggregateException)
        {
            return true;
        }
    }
}
