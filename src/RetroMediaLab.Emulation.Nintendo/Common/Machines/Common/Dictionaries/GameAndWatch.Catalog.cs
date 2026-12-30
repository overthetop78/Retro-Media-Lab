namespace RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Dictionaries;

/// <summary>Classement des appareils physiques Game & Watch, indépendant de leurs boards.</summary>
internal static class GameAndWatchCatalog
{
    internal static IReadOnlyDictionary<string, (string GroupId, string SeriesResourceKey)> Machines { get; } =
        new Dictionary<string, (string GroupId, string SeriesResourceKey)>(StringComparer.Ordinal)
        {
            [ModelConstants.GameWatchChef] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesWideScreen),
            [ModelConstants.GameWatchEgg] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesWideScreen),
            [ModelConstants.GameWatchFireWideScreen] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesWideScreen),
            [ModelConstants.GameWatchFireAttack] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesWideScreen),
            [ModelConstants.GameWatchMickeyMouse] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesWideScreen),
            [ModelConstants.GameWatchOctopus] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesWideScreen),
            [ModelConstants.GameWatchMickeyAndDonald] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesMultiScreenVertical),
            [ModelConstants.GameWatchGreenHouse] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesMultiScreenVertical),
            [ModelConstants.GameWatchDonkeyKongII] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesMultiScreenVertical),
            [ModelConstants.GameWatchPinball] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesMultiScreenVertical),
            [ModelConstants.GameWatchSafebuster] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesMultiScreenVertical),
            [ModelConstants.GameWatchSquish] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesMultiScreenVertical),
            [ModelConstants.GameWatchMarioBros] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesMultiScreenHorizontal),
            [ModelConstants.GameWatchRainShower] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesMultiScreenHorizontal),
            [ModelConstants.GameWatchDonkeyKongJr] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesNewWideScreen),
            [ModelConstants.GameWatchMariosCementFactory] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesNewWideScreen),
            [ModelConstants.GameWatchTropicalFish] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesNewWideScreen),
            [ModelConstants.GameWatchManholeNewWideScreen] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesNewWideScreen),
            [ModelConstants.GameWatchLifeboat] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesMultiScreenHorizontal),
            [ModelConstants.GameWatchBombSweeper] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesMultiScreenVertical),
            [ModelConstants.GameWatchGoldCliff] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesMultiScreenVertical),
            [ModelConstants.GameWatchZelda] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesMultiScreenVertical),
            [ModelConstants.GameWatchBlackJack] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesMultiScreenVertical),
            [ModelConstants.GameWatchDonkeyKong] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesMultiScreenVertical),
            [ModelConstants.GameWatchOilPanic] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesMultiScreenVertical),
            [ModelConstants.GameWatchParachute] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesWideScreen),
            [ModelConstants.GameWatchPopeye] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesWideScreen),
            [ModelConstants.GameWatchSnoopyTennis] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesWideScreen),
            [ModelConstants.GameWatchTurtleBridge] = (ModelConstants.GameWatch, ModelResourceConstants.GameWatchSeriesWideScreen),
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
