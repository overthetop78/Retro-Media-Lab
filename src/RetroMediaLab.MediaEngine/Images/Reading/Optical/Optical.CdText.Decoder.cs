using RetroMediaLab.MediaEngine.Enums;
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
            ?? throw new OpticalCdTextDecodingException(OpticalCdTextDiagnosticCode.ShiftJisUnavailable));

    public static OpticalCdTextMetadata Decode(
        IReadOnlyList<OpticalCdTextPack> packs)
    {
        ArgumentNullException.ThrowIfNull(packs);

        var blocks = new List<OpticalCdTextBlock>();
        var diagnostics = new List<OpticalCdTextDiagnostic>();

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
                exception is OpticalCdTextDecodingException or DecoderFallbackException)
            {
                diagnostics.Add(GetDiagnostic(exception) with { BlockNumber = group.Key });
            }
        }

        return new OpticalCdTextMetadata(
            blocks.AsReadOnly(),
            diagnostics.AsReadOnly());
    }

    private static OpticalCdTextDiagnostic GetDiagnostic(Exception exception)
        => exception is OpticalCdTextDecodingException decoding
            ? decoding.Diagnostic
            : new(OpticalCdTextDiagnosticCode.InvalidCharacterData, []);

    private static OpticalCdTextPack[] OrderAndValidatePacks(
        IEnumerable<OpticalCdTextPack> source)
    {
        var unique = new SortedDictionary<int, OpticalCdTextPack>();

        foreach (OpticalCdTextPack pack in source)
        {
            if (OpticalCdTextReader.IsChecksumValid(pack) is false)
            {
                throw new OpticalCdTextDecodingException(OpticalCdTextDiagnosticCode.InvalidPackChecksum, pack.Sequence);
            }

            if (unique.TryGetValue(pack.Sequence, out var previous))
            {
                if (!previous.BinaryData.Span.SequenceEqual(
                        pack.BinaryData.Span))
                {
                    throw new OpticalCdTextDecodingException(OpticalCdTextDiagnosticCode.ConflictingSequence, pack.Sequence);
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
                throw new OpticalCdTextDecodingException(OpticalCdTextDiagnosticCode.MissingSequence);
            }
        }

        return unique.Values.ToArray();
    }

    private static OpticalCdTextBlock DecodeBlock(
        int blockNumber,
        OpticalCdTextPack[] packs,
        List<OpticalCdTextDiagnostic> diagnostics)
    {
        byte[] information = ReadSizeInformation(packs);

        int firstTrack = information[FirstTrackOffset];
        int lastTrack = information[LastTrackOffset];
        byte encoding = information[0];
        bool doubleByte = packs[0].DoubleByte;
        if (packs.Any(pack => pack.DoubleByte != doubleByte)
            || (encoding is Latin1Encoding or AsciiEncoding) && doubleByte
            || (encoding is ShiftJisEncoding or KoreanEncoding or MandarinEncoding)
                && doubleByte != packs.Any(pack => pack.Type is >= Title and <= Message && !HasExtension(pack)))
        {
            throw new OpticalCdTextDecodingException(OpticalCdTextDiagnosticCode.InconsistentDoubleByteFlag);
        }


        if (firstTrack is < 1 or > MaximumTrackNumber ||
            lastTrack < firstTrack ||
            lastTrack > MaximumTrackNumber)
        {
            throw new OpticalCdTextDecodingException(OpticalCdTextDiagnosticCode.InvalidTrackRange);
        }

        if (information[LastSequencesOffset + blockNumber] !=
            packs[^1].Sequence)
        {
            throw new OpticalCdTextDecodingException(OpticalCdTextDiagnosticCode.SequenceCountMismatch);
        }

        for (int i = 0; i < PackTypeCount; i++)
        {
            int type = Title + i;

            if (packs.Count(pack => pack.Type == type) !=
                information[PackCountsOffset + i])
            {
                throw new OpticalCdTextDecodingException(OpticalCdTextDiagnosticCode.PackCountMismatch, type);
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
                        diagnostics.Add(new OpticalCdTextDiagnostic(OpticalCdTextDiagnosticCode.RawTypePreserved,
                            Array.AsReadOnly<object>([group.Key])) { BlockNumber = blockNumber });
                        break;
                }
            }
            catch (Exception exception) when (
                exception is OpticalCdTextDecodingException or DecoderFallbackException)
            {
                diagnostics.Add(GetDiagnostic(exception) with { BlockNumber = blockNumber, PackType = group.Key });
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
            throw new OpticalCdTextDecodingException(OpticalCdTextDiagnosticCode.IncompleteSizeInformation);
        }

        for (int i = 0; i < SizeInformationPackCount; i++)
        {
            if (sizePacks[i].TrackNumber != i)
            {
                throw new OpticalCdTextDecodingException(OpticalCdTextDiagnosticCode.InvalidSizeInformationElement);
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
