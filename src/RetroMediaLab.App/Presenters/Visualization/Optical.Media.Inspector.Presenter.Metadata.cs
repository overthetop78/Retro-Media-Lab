using System.Globalization;
using RetroMediaLab.MediaEngine.Enums;
using RetroMediaLab.App.Constants.Controls.Visual;
using RetroMediaLab.App.Contracts.Rendering.Optical;
using RetroMediaLab.App.Contracts.ViewModels.Visualization;
using RetroMediaLab.MediaEngine.Constants;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.MediaEngine.Images.Models.Optical;
using static RetroMediaLab.App.Constants.Localization.DiskImageResourceKeys;

namespace RetroMediaLab.App.Presenters.Visualization;

public sealed partial class OpticalMediaInspectorPresenter
{
    private void AppendOpticalMetadata(
        MediaImageDocument document,
        OpticalMediaTrack? selection,
        List<MediaInspectorSection> sections)
    {
        if (document.Representation is not
            OpticalMediaImageRepresentation optical)
        {
            return;
        }

        OpticalTrackDescriptor? selectedTrack =
            selection is null
                ? null
                : optical.Tracks?.FirstOrDefault(track =>
                    track.SessionNumber == selection.SessionNumber &&
                    track.TrackNumber == selection.TrackNumber);

        AppendCatalogMetadata(
            optical,
            selectedTrack,
            sections);

        AppendDeclaredMetadata(
            document.Metadata,
            sections,
            Localize(VisualDiscMetadataTitle));

        if (selectedTrack is not null)
        {
            AppendDeclaredMetadata(
                selectedTrack.Metadata,
                sections,
                Localize(VisualTrackMetadataTitle));
        }

        OpticalCdTextMetadata cdText = optical.CdTextMetadata;

        foreach (OpticalCdTextBlock block in cdText.Blocks)
        {
            AppendCdTextBlock(
                block,
                selectedTrack?.TrackNumber,
                sections);
        }

        AppendCdTextDiagnostics(
            optical,
            cdText,
            sections);
    }

    private void AppendCatalogMetadata(
        OpticalMediaImageRepresentation optical,
        OpticalTrackDescriptor? selectedTrack,
        List<MediaInspectorSection> sections)
    {
        var entries = new List<MediaInspectorEntry>();

        var catalogs = optical.Tracks?
            .Select(track => track.CatalogNumber)
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .ToArray() ?? [];

        foreach (string catalog in catalogs)
        {
            AddMetadataValue(
                entries,
                VisualMediaCatalogNumberLabel,
                catalog);
        }

        AddMetadataValue(
            entries,
            VisualTrackIsrcLabel,
            selectedTrack?.Isrc);

        if (entries.Count > 0)
        {
            sections.Add(new MediaInspectorSection(
                Localize(VisualOpticalIdentifiersTitle),
                ControlVisualConstants.InformationGlyph,
                entries));
        }
    }

    private void AppendDeclaredMetadata(
        IReadOnlyDictionary<string, string> metadata,
        List<MediaInspectorSection> sections,
        string title)
    {
        var entries = new List<MediaInspectorEntry>();

        AddMetadataValue(
            entries,
            VisualCdTextTitleLabel,
            metadata.GetValueOrDefault(CueSheetConstants.Title));

        AddMetadataValue(
            entries,
            VisualCdTextPerformerLabel,
            metadata.GetValueOrDefault(CueSheetConstants.Performer));

        AddMetadataValue(
            entries,
            VisualCdTextSongwriterLabel,
            metadata.GetValueOrDefault(CueSheetConstants.Songwriter));

        if (entries.Count > 0)
        {
            sections.Add(new MediaInspectorSection(
                title,
                ControlVisualConstants.InformationGlyph,
                entries));
        }
    }

    private void AppendCdTextBlock(
        OpticalCdTextBlock block,
        int? trackNumber,
        List<MediaInspectorSection> sections)
    {
        var entries = new List<MediaInspectorEntry>
        {
            new(
                Localize(VisualCdTextLanguageCodeLabel),
                $"0x{block.LanguageCode:X2}"),

            new(
                Localize(VisualCdTextEncodingLabel),
                GetCdTextEncodingName(block.CharacterCode)),

            new(
                Localize(VisualCdTextFlagsLabel),
                $"0x{block.Flags:X2}")
        };

        AddCdTextFields(
            entries,
            block,
            0);

        AddMetadataValue(
            entries,
            VisualCdTextIdentificationLabel,
            block.GetDiscIdentification());

        AddMetadataValue(
            entries,
            VisualCdTextUpcEanLabel,
            block.GetUpcEan());

        if (block.GenreCode is ushort genre)
        {
            entries.Add(new MediaInspectorEntry(
                Localize(VisualCdTextGenreCodeLabel),
                $"0x{genre:X4}"));
        }

        AddMetadataValue(
            entries,
            VisualCdTextGenreLabel,
            block.GenreDescription);

        if (block.Toc is { } toc)
        {
            entries.Add(new MediaInspectorEntry(
                Localize(VisualCdTextLeadOutLabel),
                FormatMsf(toc.LeadOutAbsoluteFrame)));
        }

        sections.Add(new MediaInspectorSection(
            Localize(
                VisualCdTextDiscBlockTitle,
                block.Number),
            ControlVisualConstants.InformationGlyph,
            entries));

        if (trackNumber is not int number ||
            number < block.FirstTrack ||
            number > block.LastTrack)
        {
            return;
        }

        var trackEntries = new List<MediaInspectorEntry>();

        AddCdTextFields(
            trackEntries,
            block,
            number);

        AddMetadataValue(
            trackEntries,
            VisualCdTextIsrcLabel,
            block.GetIsrc(number));

        if (block.Toc is { } trackToc &&
            trackToc.TrackAbsoluteFrames.TryGetValue(
                number,
                out int frame))
        {
            trackEntries.Add(new MediaInspectorEntry(
                Localize(VisualCdTextStartLabel),
                FormatMsf(frame)));
        }

        foreach (OpticalCdTextInterval interval in
            block.Intervals.Where(item => item.TrackNumber == number))
        {
            trackEntries.Add(new MediaInspectorEntry(
                Localize(
                    VisualCdTextIntervalLabel,
                    interval.Priority,
                    interval.IntervalCount),
                $"{FormatMsf(interval.StartAbsoluteFrame)} — " +
                $"{FormatMsf(interval.EndAbsoluteFrame)}"));
        }

        if (trackEntries.Count > 0)
        {
            sections.Add(new MediaInspectorSection(
                Localize(
                    VisualCdTextTrackBlockTitle,
                    number,
                    block.Number),
                ControlVisualConstants.InformationGlyph,
                trackEntries));
        }
    }

    private void AddCdTextFields(
        List<MediaInspectorEntry> entries,
        OpticalCdTextBlock block,
        int trackNumber)
    {
        AddMetadataValue(
            entries,
            VisualCdTextTitleLabel,
            block.GetTitle(trackNumber));

        AddMetadataValue(
            entries,
            VisualCdTextPerformerLabel,
            block.GetPerformer(trackNumber));

        AddMetadataValue(
            entries,
            VisualCdTextSongwriterLabel,
            block.GetSongwriter(trackNumber));

        AddMetadataValue(
            entries,
            VisualCdTextComposerLabel,
            block.GetComposer(trackNumber));

        AddMetadataValue(
            entries,
            VisualCdTextArrangerLabel,
            block.GetArranger(trackNumber));

        AddMetadataValue(
            entries,
            VisualCdTextMessageLabel,
            block.GetMessage(trackNumber));

        AddMetadataValue(
            entries,
            VisualCdTextClosedInformationLabel,
            block.GetClosedInformation(trackNumber));
    }

    private void AppendCdTextDiagnostics(
        OpticalMediaImageRepresentation optical,
        OpticalCdTextMetadata cdText,
        List<MediaInspectorSection> sections)
    {
        if (optical.CdTextPacks.Count == 0)
            return;

        var entries = new List<MediaInspectorEntry>
        {
            new(
                Localize(VisualCdTextPackCountLabel),
                optical.CdTextPacks.Count.ToString()),

            new(
                Localize(VisualCdTextBlockCountLabel),
                cdText.Blocks.Count.ToString()),

            new(
                Localize(VisualCdTextMissingCrcCountLabel),
                optical.CdTextPacks.Count(pack =>
                    pack.RecordedChecksum is null).ToString())
        };

        foreach (OpticalCdTextDiagnostic diagnostic in cdText.Diagnostics)
        {
            entries.Add(new MediaInspectorEntry(
                Localize(VisualCdTextDiagnosticLabel),
                LocalizeCdTextDiagnostic(diagnostic)));
        }

        sections.Add(new MediaInspectorSection(
            Localize(VisualCdTextInformationTitle),
            ControlVisualConstants.InformationGlyph,
            entries));
    }

    private void AddMetadataValue(
        List<MediaInspectorEntry> entries,
        string key,
        string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            entries.Add(new MediaInspectorEntry(
                Localize(key),
                value));
        }
    }

    private string GetCdTextEncodingName(byte encoding)
        => encoding switch
        {
            OpticalCdTextConstants.Latin1Encoding =>
                Localize(VisualCdTextEncodingLatin1),

            OpticalCdTextConstants.AsciiEncoding =>
                Localize(VisualCdTextEncodingAscii),

            OpticalCdTextConstants.ShiftJisEncoding =>
                Localize(VisualCdTextEncodingShiftJis),

            _ => $"0x{encoding:X2}"
        };

    private static string FormatMsf(int frame)
    {
        const int framesPerSecond =
            CueSheetConstants.FramesPerSecond;

        const int secondsPerMinute =
            CueSheetConstants.SecondsPerMinute;

        const int framesPerMinute =
            framesPerSecond * secondsPerMinute;

        return $"{frame / framesPerMinute:D2}:" +
               $"{frame / framesPerSecond % secondsPerMinute:D2}:" +
               $"{frame % framesPerSecond:D2}";
    }
    private string LocalizeCdTextDiagnostic(OpticalCdTextDiagnostic diagnostic)
    {
        object[] arguments = diagnostic.Arguments.ToArray();
        if (diagnostic.Code is OpticalCdTextDiagnosticCode.RawTypePreserved
            or OpticalCdTextDiagnosticCode.PackCountMismatch
            or OpticalCdTextDiagnosticCode.UnsupportedCharacterCode)
        {
            arguments[0] = Convert.ToInt32(arguments[0], CultureInfo.InvariantCulture)
                .ToString("X2", CultureInfo.InvariantCulture);
        }
        string message = Localize(CdTextDiagnosticResourceKeys[diagnostic.Code], arguments);
        if (diagnostic.PackType is byte type)
            message = Localize(VisualCdTextDiagnosticTypeDiagnostic,
                type.ToString("X2", CultureInfo.InvariantCulture), message);
        if (diagnostic.BlockNumber is int block)
            message = Localize(VisualCdTextDiagnosticBlockDiagnostic, block, message);
        return message;
    }
}
