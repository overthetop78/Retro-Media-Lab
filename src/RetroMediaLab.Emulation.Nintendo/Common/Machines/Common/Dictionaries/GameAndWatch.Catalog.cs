namespace RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Dictionaries;

/// <summary>Classement des appareils physiques Game & Watch, indépendant de leurs boards.</summary>
internal static class GameAndWatchCatalog
{
    internal static IReadOnlyDictionary<string, (string GroupId, string SeriesResourceKey)> Machines { get; } =
        new Dictionary<string, (string GroupId, string SeriesResourceKey)>(StringComparer.Ordinal)
        {
            [ModelConstants.GameWatchManhole] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesGold),
            [ModelConstants.GameWatchHelmet] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesGold),
            [ModelConstants.GameWatchLion] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesGold),
            [ModelConstants.GameWatchVermin] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesSilver),
            [ModelConstants.GameWatchFire] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesSilver),
            [ModelConstants.GameWatchJudge] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesSilver),
            [ModelConstants.GameWatchBall] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesSilver),
            [ModelConstants.GameWatchFlagman] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesSilver)
        };
}
