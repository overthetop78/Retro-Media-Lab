namespace RetroMediaLab.MediaEngine.Contracts;

public sealed record OpticalCdTextMetadata(
    IReadOnlyList<OpticalCdTextBlock> Blocks,
    IReadOnlyList<OpticalCdTextDiagnostic> Diagnostics)
{
    public OpticalCdTextBlock? GetBlock(int blockNumber)
        => Blocks.FirstOrDefault(
            block => block.Number == blockNumber);

    public OpticalCdTextBlock? GetLanguage(byte languageCode)
        => Blocks.FirstOrDefault(
            block => block.LanguageCode == languageCode);
}
