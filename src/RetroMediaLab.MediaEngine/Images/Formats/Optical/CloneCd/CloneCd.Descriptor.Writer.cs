using System.IO;
using RetroMediaLab.MediaEngine.Images.Reading.Optical;
using System.Globalization;
using System.Text;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Enums;

namespace RetroMediaLab.MediaEngine.Images.Formats.Optical.CloneCd;

public sealed class CloneCdDescriptorWriter
{
    private const string LineEnding = "\r\n";

    public async Task WriteAsync(
        CloneCdDescriptor descriptor,
        Stream destination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentNullException.ThrowIfNull(destination);

        cancellationToken.ThrowIfCancellationRequested();

        ValidateDescriptor(descriptor);

        var builder = new StringBuilder();

        AppendHeader(builder, descriptor);
        AppendDisc(builder, descriptor);
        AppendCdText(builder, descriptor);

        foreach (var session in descriptor.Sessions.OrderBy(
                     item => item.Key))
        {
            cancellationToken.ThrowIfCancellationRequested();

            AppendSection(
                builder,
                CloneCdConstants.SessionSectionPrefix +
                FormatInteger(session.Key));

            foreach (var property in session.Value.OrderBy(
                         item => item.Key,
                         StringComparer.Ordinal))
            {
                AppendInteger(
                    builder,
                    property.Key,
                    property.Value);
            }
        }

        foreach (CloneCdTocEntry entry in
                 descriptor.TocEntries.OrderBy(
                     item => item.EntryNumber))
        {
            cancellationToken.ThrowIfCancellationRequested();

            AppendTocEntry(builder, entry);
        }

        foreach (CueTrackDeclaration track in
                 descriptor.Tracks.OrderBy(item => item.Number))
        {
            cancellationToken.ThrowIfCancellationRequested();

            AppendTrack(builder, track);
        }

        await using var writer = new StreamWriter(
            destination,
            CueSheetConstants.Utf8WithoutBom,
            leaveOpen: true);

        await writer.WriteAsync(
            builder.ToString().AsMemory(),
            cancellationToken).ConfigureAwait(false);

        await writer.FlushAsync(
            cancellationToken).ConfigureAwait(false);
    }

    private static void AppendHeader(
        StringBuilder builder,
        CloneCdDescriptor descriptor)
    {
        AppendSection(
            builder,
            CloneCdConstants.HeaderSection);

        AppendInteger(
            builder,
            CloneCdConstants.VersionKey,
            descriptor.Version);
    }

    private static void AppendDisc(
        StringBuilder builder,
        CloneCdDescriptor descriptor)
    {
        AppendSection(
            builder,
            CloneCdConstants.DiscSection);

        AppendInteger(
            builder,
            CloneCdConstants.TocEntriesKey,
            descriptor.TocEntries.Count);

        AppendInteger(
            builder,
            CloneCdConstants.SessionsKey,
            descriptor.SessionCount);

        AppendInteger(
            builder,
            CloneCdConstants.DataTracksScrambledKey,
            descriptor.DataTracksScrambled);

        AppendInteger(
            builder,
            CloneCdConstants.CdTextLengthKey,
            descriptor.CdTextLength);

        if (descriptor.CatalogNumber is not null)
        {
            AppendProperty(
                builder,
                CueSheetConstants.Catalog,
                descriptor.CatalogNumber);
        }
    }

    private static void AppendCdText(
        StringBuilder builder,
        CloneCdDescriptor descriptor)
    {
        if (descriptor.CdTextPacks.Count == 0)
            return;

        AppendSection(
            builder,
            CloneCdConstants.CdTextSection);

        AppendInteger(
            builder,
            CloneCdConstants.CdTextEntriesKey,
            descriptor.CdTextPacks.Count);

        for (int index = 0;
             index < descriptor.CdTextPacks.Count;
             index++)
        {
            ReadOnlySpan<byte> data =
                descriptor.CdTextPacks[index].BinaryData.Span;

            var value = new StringBuilder(
                data.Length * 3 - 1);

            for (int offset = 0; offset < data.Length; offset++)
            {
                if (offset != 0)
                    value.Append(' ');

                value.Append(data[offset].ToString(
                    "x2",
                    CultureInfo.InvariantCulture));
            }

            AppendProperty(
                builder,
                CloneCdConstants.EntrySectionPrefix +
                    FormatInteger(index),
                value.ToString());
        }
    }

    private static void AppendTocEntry(
        StringBuilder builder,
        CloneCdTocEntry entry)
    {
        AppendSection(
            builder,
            CloneCdConstants.EntrySectionPrefix +
            FormatInteger(entry.EntryNumber));

        AppendInteger(builder,
            CloneCdConstants.SessionKey,
            entry.SessionNumber);

        AppendHexadecimal(builder,
            CloneCdConstants.PointKey,
            entry.Point);

        AppendHexadecimal(builder,
            CloneCdConstants.AdrKey,
            entry.Adr);

        AppendHexadecimal(builder,
            CloneCdConstants.ControlKey,
            entry.Control);

        AppendInteger(builder,
            CloneCdConstants.TrackNumberKey,
            entry.TrackNumber);

        AppendInteger(builder,
            CloneCdConstants.AbsoluteMinuteKey,
            entry.AbsoluteMinute);

        AppendInteger(builder,
            CloneCdConstants.AbsoluteSecondKey,
            entry.AbsoluteSecond);

        AppendInteger(builder,
            CloneCdConstants.AbsoluteFrameKey,
            entry.AbsoluteFrame);

        AppendInteger(builder,
            CloneCdConstants.AbsoluteLbaKey,
            entry.AbsoluteLba);

        AppendInteger(builder,
            CloneCdConstants.ZeroKey,
            entry.Zero);

        AppendInteger(builder,
            CloneCdConstants.PointMinuteKey,
            entry.PointMinute);

        AppendInteger(builder,
            CloneCdConstants.PointSecondKey,
            entry.PointSecond);

        AppendInteger(builder,
            CloneCdConstants.PointFrameKey,
            entry.PointFrame);

        AppendInteger(builder,
            CloneCdConstants.AbsoluteSectorKey,
            entry.PointLba);
    }

    private static void AppendTrack(
        StringBuilder builder,
        CueTrackDeclaration track)
    {
        AppendSection(
            builder,
            CloneCdConstants.TrackSectionPrefix +
            FormatInteger(track.Number));

        AppendInteger(
            builder,
            CloneCdConstants.ModeKey,
            ResolveMode(track.Mode));

        if (track.Isrc is not null)
        {
            AppendProperty(
                builder,
                CloneCdConstants.IsrcKey,
                track.Isrc);
        }

        if (track.Flags.Count > 0)
        {
            AppendProperty(
                builder,
                CloneCdConstants.FlagsKey,
                string.Join(' ', track.Flags));
        }

        foreach (OpticalTrackIndex index in track.Indexes)
        {
            AppendInteger(
                builder,
                CloneCdConstants.IndexKeyPrefix +
                FormatInteger(index.Number),
                index.RelativeSector);
        }
    }

    private static int ResolveMode(OpticalTrackMode mode)
        => mode switch
        {
            OpticalTrackMode.Audio =>
                CloneCdConstants.AudioMode,

            OpticalTrackMode.Mode1Raw2352 =>
                CloneCdConstants.Mode1,

            OpticalTrackMode.Mode2Raw2352 =>
                CloneCdConstants.Mode2,

            _ => throw new NotSupportedException(
                CloneCdConstants.UnsupportedTrackMode)
        };

    private static void ValidateDescriptor(
        CloneCdDescriptor descriptor)
    {
        if (descriptor.Version != CloneCdConstants.WritableVersion ||
            descriptor.DataTracksScrambled != 0 ||
            descriptor.CdTextPacks.Count > OpticalCdTextConstants.MaximumPacks ||
            descriptor.CdTextLength != checked(descriptor.CdTextPacks.Count * OpticalCdTextConstants.PackSize))
        {
            throw new NotSupportedException(
                CloneCdConstants.UnsupportedWriteProfile);
        }

        if (descriptor.CdTextPacks.Any(pack => OpticalCdTextReader.IsChecksumValid(pack) is false))
            throw new InvalidDataException(OpticalCdTextDiagnostics.CloneCdInvalidChecksum);

        int expectedEntry = 0;

        foreach (var entry in descriptor.TocEntries.OrderBy(
                     item => item.EntryNumber))
        {
            if (entry.EntryNumber != expectedEntry++ ||
                !descriptor.Sessions.ContainsKey(entry.SessionNumber))
            {
                throw new InvalidDataException(
                    CloneCdConstants.InvalidDescriptorValue);
            }
        }

        foreach (CueTrackDeclaration track in descriptor.Tracks)
        {
            _ = ResolveMode(track.Mode);

            if (track.PregapSectors != 0 ||
                track.PostgapSectors != 0 ||
                track.Metadata.Count != 0)
            {
                throw new NotSupportedException(
                    CloneCdConstants.UnsupportedWriteProfile);
            }

            if (!track.Indexes.Any(index =>
                    index.Number == CloneCdConstants.ProgramIndex) ||
                track.Indexes.Any(index => index.RelativeSector < 0))
            {
                throw new InvalidDataException(
                    CloneCdConstants.InvalidTrackIndexes);
            }
        }
    }

    private static void AppendSection(
        StringBuilder builder,
        string section)
    {
        builder.Append('[')
            .Append(section)
            .Append(']')
            .Append(LineEnding);
    }

    private static void AppendInteger(
        StringBuilder builder,
        string key,
        long value)
    {
        AppendProperty(builder, key, FormatInteger(value));
    }

    private static void AppendHexadecimal(
        StringBuilder builder,
        string key,
        int value)
    {
        AppendProperty(
            builder,
            key,
            "0x" + value.ToString(
                "x2",
                CultureInfo.InvariantCulture));
    }

    private static void AppendProperty(
        StringBuilder builder,
        string key,
        string value)
    {
        if (string.IsNullOrWhiteSpace(key) ||
            key.Contains('=') ||
            key.Contains('\r') ||
            key.Contains('\n') ||
            value.Contains('\r') ||
            value.Contains('\n'))
        {
            throw new InvalidDataException(
                CloneCdConstants.InvalidDescriptorValue);
        }

        builder.Append(key)
            .Append('=')
            .Append(value)
            .Append(LineEnding);
    }

    private static string FormatInteger(long value)
        => value.ToString(CultureInfo.InvariantCulture);
}