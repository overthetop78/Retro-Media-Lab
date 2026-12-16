using System.IO;
using System.Buffers.Binary;
using System.Collections.ObjectModel;
using System.Text;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using static RetroMediaLab.MediaEngine.Constants.OpticalCdTextConstants;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

public static partial class OpticalCdTextDecoder
{
    private static readonly Encoding StrictAscii =
        Encoding.GetEncoding(
            OpticalCdTextConstants.AsciiEncodingName,
            EncoderFallback.ExceptionFallback,
            DecoderFallback.ExceptionFallback);

    private static readonly Lazy<Encoding> ShiftJis =
        new(() => CodePagesEncodingProvider.Instance.GetEncoding(
            ShiftJisCodePage,
            EncoderFallback.ExceptionFallback,
            DecoderFallback.ExceptionFallback)
            ?? throw new NotSupportedException(
                OpticalCdTextDiagnostics.ShiftJisUnavailable));

    public static OpticalCdTextMetadata Decode(
        IReadOnlyList<OpticalCdTextPack> packs)
    {
        ArgumentNullException.ThrowIfNull(packs);

        var blocks = new List<OpticalCdTextBlock>();
        var diagnostics = new List<string>();

        foreach (var group in packs.GroupBy(
                     pack => pack.BlockNumber)
                     .OrderBy(group => group.Key))
        {
            try
            {
                OpticalCdTextPack[] ordered =
                    OrderAndValidatePacks(group);

                blocks.Add(DecodeBlock(
                    group.Key,
                    ordered,
                    diagnostics));
            }
            catch (Exception exception) when (
                exception is InvalidDataException
                    or NotSupportedException
                    or DecoderFallbackException)
            {
                diagnostics.Add(
                    string.Format(System.Globalization.CultureInfo.InvariantCulture, OpticalCdTextDiagnostics.BlockDiagnostic, group.Key, exception is DecoderFallbackException ? OpticalCdTextDiagnostics.InvalidCharacterData : exception.Message));
            }
        }

        return new OpticalCdTextMetadata(
            blocks.AsReadOnly(),
            diagnostics.AsReadOnly());
    }

    private static OpticalCdTextPack[] OrderAndValidatePacks(
        IEnumerable<OpticalCdTextPack> source)
    {
        var unique = new SortedDictionary<int, OpticalCdTextPack>();

        foreach (OpticalCdTextPack pack in source)
        {
            if (OpticalCdTextReader.IsChecksumValid(pack) is false)
            {
                throw new InvalidDataException(
                    string.Format(System.Globalization.CultureInfo.InvariantCulture, OpticalCdTextDiagnostics.InvalidPackChecksum, pack.Sequence));
            }

            if (unique.TryGetValue(pack.Sequence, out var previous))
            {
                if (!previous.BinaryData.Span.SequenceEqual(
                        pack.BinaryData.Span))
                {
                    throw new InvalidDataException(
                        string.Format(System.Globalization.CultureInfo.InvariantCulture, OpticalCdTextDiagnostics.ConflictingSequence, pack.Sequence));
                }

                continue;
            }

            unique.Add(pack.Sequence, pack);
        }

        int expected = 0;

        foreach (int sequence in unique.Keys)
        {
            if (sequence != expected++)
            {
                throw new InvalidDataException(
                    OpticalCdTextDiagnostics.MissingSequence);
            }
        }

        return unique.Values.ToArray();
    }

    private static OpticalCdTextBlock DecodeBlock(
        int blockNumber,
        OpticalCdTextPack[] packs,
        List<string> diagnostics)
    {
        byte[] information = ReadSizeInformation(packs);

        int firstTrack = information[FirstTrackOffset];
        int lastTrack = information[LastTrackOffset];
        byte encoding = information[0];

        if (firstTrack is < 1 or > MaximumTrackNumber ||
            lastTrack < firstTrack ||
            lastTrack > MaximumTrackNumber)
        {
            throw new InvalidDataException(
                OpticalCdTextDiagnostics.InvalidTrackRange);
        }

        if (information[LastSequencesOffset + blockNumber] !=
            packs[^1].Sequence)
        {
            throw new InvalidDataException(
                OpticalCdTextDiagnostics.SequenceCountMismatch);
        }

        for (int i = 0; i < PackTypeCount; i++)
        {
            int type = Title + i;

            if (packs.Count(pack => pack.Type == type) !=
                information[PackCountsOffset + i])
            {
                throw new InvalidDataException(
                    string.Format(System.Globalization.CultureInfo.InvariantCulture, OpticalCdTextDiagnostics.PackCountMismatch, type));
            }
        }

        var values =
            new Dictionary<int, Dictionary<byte, string>>();

        ushort? genre = null;
        string? genreDescription = null;
        OpticalCdTextToc? toc = null;
        IReadOnlyList<OpticalCdTextInterval> intervals = [];

        foreach (var group in packs
                     .Where(pack => !HasExtension(pack))
                     .GroupBy(pack => pack.Type))
        {
            var fieldPacks = group.ToArray();

            try
            {
                switch (group.Key)
                {
                    case Title:
                    case Performer:
                    case Songwriter:
                    case Composer:
                    case Arranger:
                    case Message:
                        DecodeTrackText(
                            fieldPacks,
                            encoding,
                            firstTrack,
                            lastTrack,
                            values);
                        break;

                    case ClosedInformation:
                    case UpcIsrc:
                        DecodeTrackText(
                            fieldPacks,
                            Latin1Encoding,
                            firstTrack,
                            lastTrack,
                            values);
                        break;

                    case DiscIdentification:
                        AddText(
                            values,
                            0,
                            DiscIdentification,
                            DecodeDiscText(fieldPacks, 0));
                        break;

                    case Genre:
                        byte[] genreData = JoinPayload(fieldPacks);

                        genre = BinaryPrimitives
                            .ReadUInt16BigEndian(genreData);

                        genreDescription = DecodeTerminated(
                            genreData.AsSpan(2),
                            Encoding.Latin1);

                        break;

                    case Toc:
                        toc = DecodeToc(fieldPacks);
                        break;

                    case TocAdditional:
                        intervals = DecodeIntervals(fieldPacks);
                        break;

                    case SizeInformation:
                        break;

                    default:
                        diagnostics.Add(
                            string.Format(System.Globalization.CultureInfo.InvariantCulture, OpticalCdTextDiagnostics.BlockPrefix, blockNumber) +
                            string.Format(System.Globalization.CultureInfo.InvariantCulture, OpticalCdTextDiagnostics.RawTypePreserved, group.Key));
                        break;
                }
            }
            catch (Exception exception) when (
                exception is InvalidDataException
                    or NotSupportedException
                    or DecoderFallbackException)
            {
                diagnostics.Add(
                    string.Format(System.Globalization.CultureInfo.InvariantCulture, OpticalCdTextDiagnostics.BlockTypePrefix, blockNumber) +
                    string.Format(System.Globalization.CultureInfo.InvariantCulture, OpticalCdTextDiagnostics.TypeDiagnostic, group.Key, exception is DecoderFallbackException ? OpticalCdTextDiagnostics.InvalidCharacterData : exception.Message));
            }
        }

        var text = new ReadOnlyDictionary<
            int, IReadOnlyDictionary<byte, string>>(
            values.ToDictionary(
                entry => entry.Key,
                entry => (IReadOnlyDictionary<byte, string>)
                    new ReadOnlyDictionary<byte, string>(entry.Value)));

        return new OpticalCdTextBlock(
            blockNumber,
            information[LanguageCodesOffset + blockNumber],
            encoding,
            firstTrack,
            lastTrack,
            information[FlagsOffset],
            Array.AsReadOnly(information.AsSpan(
                PackCountsOffset, PackTypeCount).ToArray()),
            Array.AsReadOnly(information.AsSpan(
                LastSequencesOffset, MaximumBlocks).ToArray()),
            Array.AsReadOnly(information.AsSpan(
                LanguageCodesOffset, MaximumBlocks).ToArray()),
            text,
            genre,
            genreDescription,
            toc,
            intervals);
    }

    private static byte[] ReadSizeInformation(
        OpticalCdTextPack[] packs)
    {
        var information = new byte[SizeInformationLength];

        var sizePacks = packs.Where(pack =>
                pack.Type == SizeInformation &&
                !HasExtension(pack))
            .OrderBy(pack => pack.TrackNumber)
            .ToArray();

        if (sizePacks.Length != SizeInformationPackCount)
        {
            throw new InvalidDataException(
                OpticalCdTextDiagnostics.IncompleteSizeInformation);
        }

        for (int i = 0; i < SizeInformationPackCount; i++)
        {
            if (sizePacks[i].TrackNumber != i)
            {
                throw new InvalidDataException(
                    OpticalCdTextDiagnostics.InvalidSizeInformationElement);
            }

            sizePacks[i].Payload.Span.CopyTo(
                information.AsSpan(i * PayloadSize));
        }

        return information;
    }

    private static bool HasExtension(OpticalCdTextPack pack)
        => (pack.BinaryData.Span[TrackOffset] &
            ExtensionMask) != 0;

    private static byte[] JoinPayload(
        OpticalCdTextPack[] packs)
    {
        var result = new byte[packs.Length * PayloadSize];

        for (int i = 0; i < packs.Length; i++)
        {
            packs[i].Payload.Span.CopyTo(
                result.AsSpan(i * PayloadSize, PayloadSize));
        }

        return result;
    }

    private static string DecodeDiscText(
        OpticalCdTextPack[] packs,
        int offset)
        => DecodeTerminated(
            JoinPayload(packs).AsSpan(offset),
            Encoding.Latin1);

    private static string DecodeTerminated(
        ReadOnlySpan<byte> data,
        Encoding encoding)
    {
        int end = data.IndexOf((byte)0);

        return encoding.GetString(
            end >= 0 ? data[..end] : data);
    }
}
