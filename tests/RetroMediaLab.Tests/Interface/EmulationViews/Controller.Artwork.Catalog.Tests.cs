using RetroMediaLab.App.Views.Controls.Options.ControllerVisualization;
using System.Collections;
using System.Reflection;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.App.Contracts.Input;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Tests.Interface.EmulationViews;

public sealed class ControllerArtworkCatalogTests
{
    private const string DefinitionsFieldName = "ProfileDefinitions";
    private const string LazyValuePropertyName = "Value";
    private const string DefinitionPropertyName = "Value";
    private const string ZonesPropertyName = "Zones";

    [Theory]
    [InlineData(PeripheralHardwareIds.SonyPsp2000, 16)]
    [InlineData(PeripheralHardwareIds.SonyPsp3000, 16)]
    [InlineData(PeripheralHardwareIds.SonyPspGo, 14)]
    public void PspVariantsHaveDistinctNativeButtonZones(string visualId, int expected)
    {
        var lazy = typeof(ControllerArtworkCatalog).GetField(DefinitionsFieldName, BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        var definitions = Assert.IsAssignableFrom<IEnumerable>(lazy.GetType().GetProperty(LazyValuePropertyName)!.GetValue(lazy));
        var entry = Assert.Single(definitions.Cast<object>(), item => (string)item.GetType().GetProperty("Key")!.GetValue(item)! == visualId);
        var definition = entry.GetType().GetProperty(DefinitionPropertyName)!.GetValue(entry)!;
        var zones = Assert.IsAssignableFrom<IEnumerable<ControllerVisualZone>>(definition.GetType().GetProperty(ZonesPropertyName)!.GetValue(definition)).ToArray();
        Assert.Equal(expected, zones.Length);
        Assert.Equal(expected, zones.Select(zone => zone.Control).Distinct().Count());
        Assert.Contains(zones, zone => zone.Control == EmulationControllerVisualControl.Start);
        Assert.Contains(zones, zone => zone.Control == EmulationControllerVisualControl.Option);
        Assert.Contains(zones, zone => zone.Control == EmulationControllerVisualControl.StickUp);
        Assert.All(zones, zone =>
        {
            Assert.InRange(zone.XPercent, 0, 100 - zone.WidthPercent);
            Assert.InRange(zone.YPercent, 0, 100 - zone.HeightPercent);
        });
        if (visualId == PeripheralHardwareIds.SonyPspGo)
            Assert.DoesNotContain(zones, zone => zone.Control is EmulationControllerVisualControl.LeftShoulder or EmulationControllerVisualControl.RightShoulder);
    }

    [Fact]
    public void EveryControllerProfileHasInitializedZones()
    {
        var field = typeof(ControllerArtworkCatalog).GetField(DefinitionsFieldName, BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(field);

        var lazy = field.GetValue(null);
        Assert.NotNull(lazy);
        var definitions = lazy.GetType().GetProperty(LazyValuePropertyName)?.GetValue(lazy) as IEnumerable;
        Assert.NotNull(definitions);
        Assert.NotEmpty(definitions);

        foreach (var entry in definitions)
        {
            Assert.NotNull(entry);
            var definition = entry.GetType().GetProperty(DefinitionPropertyName)?.GetValue(entry);
            Assert.NotNull(definition);
            var zones = definition.GetType().GetProperty(ZonesPropertyName)?.GetValue(definition) as IEnumerable;
            Assert.NotNull(zones);
            var key = entry.GetType().GetProperty("Key")?.GetValue(entry) as string;
            if (key is PeripheralHardwareIds.DreamcastKeyboard
                or PeripheralHardwareIds.SonyEyeToy or PeripheralHardwareIds.SonySingStar or PeripheralHardwareIds.SonyUsbKeyboard
                or PeripheralHardwareIds.SonySingStarWireless or PeripheralHardwareIds.SonySocomHeadset
                or PeripheralHardwareIds.SonyLogitechVantage or PeripheralHardwareIds.SonyRockBandMicrophone
                or PeripheralHardwareIds.SonyGuitarHeroMicrophone)
                Assert.Empty(zones);
            else
                Assert.NotEmpty(zones);
        }
    }
}
