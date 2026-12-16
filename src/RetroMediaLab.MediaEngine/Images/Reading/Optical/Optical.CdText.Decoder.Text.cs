using RetroMediaLab.MediaEngine.Constants;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using RetroMediaLab.MediaEngine.Contracts;
using static RetroMediaLab.MediaEngine.Constants.OpticalCdTextConstants;

namespace RetroMediaLab.MediaEngine.Images.Reading.Optical;

public static partial class OpticalCdTextDecoder
{
    private static void DecodeTrackText(
        OpticalCdTextPack[] packs,
        byte characterCode,
        int firstTrack,
        int lastTrack,
        Dictionary<int, Dictionary<byte, string>> destination)
    {
        Encoding encoding = characterCode switch
        {
            Latin1Encoding => Encoding.Latin1,
            AsciiEncoding => StrictAscii,
            ShiftJisEncoding => ShiftJis.Value,

            _ => throw new NotSupportedException(
                string.Format(System.Globalization.CultureInfo.InvariantCulture, OpticalCdTextDiagnostics.UnsupportedCharacterCode, characterCode))
        };

        bool doubleByte = characterCode == ShiftJisEncoding;
        int width = doubleByte ? 2 : 1;

        var field = new Dictionary<int, string>();
        var buffer = new List<byte>();

        int track = packs[0].TrackNumber;

        if (track != 0 &&
            (track < firstTrack || track > lastTrack))
        {
            throw new InvalidDataException(
                OpticalCdTextDiagnostics.InvalidStartingTrack);
        }

        byte type = packs[0].Type;
        string? previous = null;

        bool finished = false;

        foreach (OpticalCdTextPack pack in packs)
        {
            if (finished)
            {
                throw new InvalidDataException(
                    OpticalCdTextDiagnostics.UnexpectedContinuation);
            }

            int position = Math.Min(
                buffer.Count / width,
                MaximumCharacterPosition);

            if (pack.TrackNumber != track ||
                pack.CharacterPosition != position)
            {
                throw new InvalidDataException(
                    OpticalCdTextDiagnostics.InvalidStringContinuation);
            }

            ReadOnlySpan<byte> payload = pack.Payload.Span;

            for (int offset = 0;
                 offset < payload.Length;
                 offset += width)
            {
                byte first = payload[offset];
                byte second = width == 2 ? payload[offset + 1] : (byte)0;

                bool terminator = first == 0 &&
                    (width == 1 || second == 0);

                if (finished)
                {
                    if (!terminator)
                        throw new InvalidDataException(
                            OpticalCdTextDiagnostics.NonzeroPadding);

                    continue;
                }

                if (!terminator)
                {
                    buffer.Add(first);

                    if (doubleByte)
                        buffer.Add(second);

                    continue;
                }

                string value;

                bool repeat =
                    buffer.Count == width &&
                    buffer.All(value => value == RepeatCharacter);

                if (repeat && type is >= Title and <= Message)
                {
                    if (track <= firstTrack ||
                        string.IsNullOrEmpty(previous))
                    {
                        throw new InvalidDataException(
                            OpticalCdTextDiagnostics.InvalidRepeatMarker);
                    }

                    value = previous;
                }
                else
                {
                    value = DecodeCharacters(
                        CollectionsMarshal.AsSpan(buffer),
                        encoding,
                        doubleByte);
                }

                field.Add(track, value);
                previous = value;

                buffer.Clear();

                if (track == lastTrack)
                {
                    finished = true;
                    continue;
                }

                track = track == 0
                    ? firstTrack
                    : track + 1;
            }
        }

        if (buffer.Count != 0)
        {
            throw new InvalidDataException(
                OpticalCdTextDiagnostics.UnterminatedString);
        }

        foreach (var entry in field)
        {
            AddText(
                destination,
                entry.Key,
                type,
                entry.Value);
        }
    }

    private static string DecodeCharacters(
        ReadOnlySpan<byte> data,
        Encoding encoding,
        bool doubleByte)
    {
        if (!doubleByte)
            return encoding.GetString(data);

        // Le regroupement des octets reste conforme
        // au découpage DBCC des packs.
        return encoding.GetString(data);
    }

    private static void AddText(
        Dictionary<int, Dictionary<byte, string>> destination,
        int track,
        byte type,
        string value)
    {
        if (!destination.TryGetValue(track, out var fields))
        {
            fields = new Dictionary<byte, string>();
            destination.Add(track, fields);
        }

        if (!fields.TryAdd(type, value))
        {
            throw new InvalidDataException(
                OpticalCdTextDiagnostics.DuplicateField);
        }
    }
}
