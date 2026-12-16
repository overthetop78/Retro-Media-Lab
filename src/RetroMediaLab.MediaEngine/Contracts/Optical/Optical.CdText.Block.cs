using RetroMediaLab.MediaEngine.Constants;

namespace RetroMediaLab.MediaEngine.Contracts;

public sealed record OpticalCdTextBlock(
    int Number,
    byte LanguageCode,
    byte CharacterCode,
    int FirstTrack,
    int LastTrack,
    byte Flags,
    IReadOnlyList<byte> PackCounts,
    IReadOnlyList<byte> LastSequences,
    IReadOnlyList<byte> LanguageCodes,
    IReadOnlyDictionary<int, IReadOnlyDictionary<byte, string>> Text,
    ushort? GenreCode,
    string? GenreDescription,
    OpticalCdTextToc? Toc,
    IReadOnlyList<OpticalCdTextInterval> Intervals)
{
    public string? GetText(int trackNumber, byte type)
        => Text.TryGetValue(trackNumber, out var fields)
            && fields.TryGetValue(type, out var value)
                ? value
                : null;
public string? GetTitle(int trackNumber = 0)
    => GetText(trackNumber, OpticalCdTextConstants.Title);

public string? GetPerformer(int trackNumber = 0)
    => GetText(trackNumber, OpticalCdTextConstants.Performer);

public string? GetSongwriter(int trackNumber = 0)
    => GetText(trackNumber, OpticalCdTextConstants.Songwriter);

public string? GetComposer(int trackNumber = 0)
    => GetText(trackNumber, OpticalCdTextConstants.Composer);

public string? GetArranger(int trackNumber = 0)
    => GetText(trackNumber, OpticalCdTextConstants.Arranger);

public string? GetMessage(int trackNumber = 0)
    => GetText(trackNumber, OpticalCdTextConstants.Message);

public string? GetDiscIdentification()
    => GetText(0, OpticalCdTextConstants.DiscIdentification);

public string? GetClosedInformation(int trackNumber = 0)
    => GetText(trackNumber, OpticalCdTextConstants.ClosedInformation);

public string? GetUpcEan()
    => GetText(0, OpticalCdTextConstants.UpcIsrc);

public string? GetIsrc(int trackNumber)
    => trackNumber > 0
        ? GetText(trackNumber, OpticalCdTextConstants.UpcIsrc)
        : null;
}
