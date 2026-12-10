using System.IO;
using System.Text;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Enums;

namespace RetroMediaLab.MediaEngine.Images.Formats.Optical.DiscJuggler;

public sealed partial class DiscJugglerCdiWriter
{
    private static void WriteDescriptor(Stream output, IReadOnlyList<OpticalTrackDescriptor> tracks, long descriptorOffset, ushort mediumType, string? discText)
    {
        using var writer = new BinaryWriter(output, Encoding.ASCII, leaveOpen: true);
        writer.Write(checked((byte)tracks[^1].SessionNumber));
        foreach (var session in tracks.GroupBy(track => track.SessionNumber))
        {
            var sessionTracks = session.ToArray();
            WriteSession(writer, sessionTracks.Length);
            for (int i = 0; i < sessionTracks.Length; i++)
                WriteTrackDescriptor(writer, sessionTracks[i], tracks.Count, i, i == sessionTracks.Length - 1, mediumType);
        }
        WriteSession(writer, 0);
        WriteHeader(writer, tracks.Count, mediumType);
        writer.Write(checked((uint)tracks.Max(track => track.FirstSector + track.SectorCount + track.PostgapSectors)));
        writer.Write((byte)0); // No volume-name override.
        writer.Write((byte)0);
        writer.Write(1u);
        writer.Write(1u);
        writer.Write(tracks[0].CatalogNumber is { } catalog ? Encoding.ASCII.GetBytes(catalog) : new byte[13]);
        writer.Write(tracks[0].CatalogNumber is null ? 0u : 1u);
        byte[] text = discText is null ? [] : Convert.FromBase64String(discText);
        writer.Write((uint)text.Length);
        writer.Write(text);
        writer.Write(new byte[8]);
        writer.Write(DiscJugglerCdiConstants.Version35);
        writer.Write(checked((uint)(output.Position + sizeof(uint) - descriptorOffset)));
    }

    private static void WriteSession(BinaryWriter writer, int tracks)
    {
        var session = new byte[15];
        session[1] = checked((byte)tracks);
        session[9] = 1;
        session[13] = session[14] = 0xff;
        writer.Write(session);
    }

    private static void WriteHeader(BinaryWriter writer, int totalTracks, ushort mediumType)
    {
        writer.Write(new byte[] { 0xff, 0xff, 0, 0, 1, 0, 0, 0, 0xff, 0xff, 0xff, 0xff });
        writer.Write((uint)totalTracks << 24);
        writer.Write((byte)0);
        var header = new byte[29];
        header[11] = 2;
        header[22] = 0x80;
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(23), 360000);
        writer.Write(header);
        writer.Write(mediumType);
    }

    private static void WriteTrackDescriptor(BinaryWriter writer, OpticalTrackDescriptor track, int totalTracks, int sessionTrackIndex, bool lastTrack, ushort mediumType)
    {
        long pregap = OutputPregap(track);
        uint length = checked((uint)(pregap + track.SectorCount + track.PostgapSectors));
        uint mode = track.IsAudio ? 0u : track.Mode is OpticalTrackMode.Mode1Data2048 or OpticalTrackMode.Mode1Raw2352 ? 1u : 2u;
        WriteHeader(writer, totalTracks, mediumType);
        var indexes = track.Indexes.Where(index => index.Number > 0).ToArray();
        writer.Write(checked((ushort)(Math.Max(1, indexes.Length) + 1)));
        writer.Write(checked((uint)pregap));
        if (indexes.Length == 0)
            writer.Write(checked((uint)track.SectorCount));
        else
            for (int i = 0; i < indexes.Length; i++)
                writer.Write(checked((uint)((i + 1 < indexes.Length ? indexes[i + 1].RelativeSector : track.SectorCount) - indexes[i].RelativeSector)));
        writer.Write(track.Metadata.TryGetValue("cdiCdTextCount", out string? textCount)
            ? uint.Parse(textCount, System.Globalization.CultureInfo.InvariantCulture) : 0u);
        if (track.Metadata.TryGetValue("cdiCdText", out string? text))
            writer.Write(Convert.FromBase64String(text));
        writer.Write((ushort)0);
        writer.Write(mode);
        writer.Write(0u);
        writer.Write((uint)(track.SessionNumber - 1));
        writer.Write((uint)sessionTrackIndex);
        writer.Write(checked((uint)(track.FirstSector + 150 - pregap)));
        writer.Write(length);
        writer.Write(new byte[16]);
        uint readMode = track.HasSubchannels ? track.SubchannelBytesPerSector == 16 ? 3u : 4u
            : track.StoredSectorSize switch { 2048 => 0u, 2336 => 1u, _ => 2u };
        writer.Write(readMode);
        uint control = track.IsAudio ? 0u : 4u;
        foreach (string flag in track.Flags)
            control |= flag switch { "PRE" => 1u, "DCP" => 2u, "4CH" => 8u, _ => 0u };
        writer.Write(control);
        writer.Write((byte)0);
        writer.Write(length);
        writer.Write(0u);
        writer.Write(track.Isrc is { } isrc ? Encoding.ASCII.GetBytes(isrc) : new byte[12]);
        writer.Write(track.Isrc is null ? 0u : 1u);
        writer.Write((byte)0);
        writer.Write(ulong.MaxValue);
        var tail = new byte[90];
        tail[0] = 1;
        tail[4] = 0x80;
        tail[8] = 2;
        tail[12] = 16;
        tail[16] = 0x44;
        tail[17] = 0xac;
        tail.AsSpan(62, 4).Fill(0xff);
        tail[78] = lastTrack ? (byte)mode : (byte)0;
        tail[84] = lastTrack ? (byte)0 : (byte)1;
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(tail.AsSpan(86),
            lastTrack ? checked((uint)(track.FirstSector + 150 + track.SectorCount + track.PostgapSectors)) : 0xffff0000u);
        writer.Write(tail);
    }
}
