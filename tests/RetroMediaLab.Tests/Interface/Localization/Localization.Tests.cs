using RetroMediaLab.App.Dictionaries.Localization;
using RetroMediaLab.Tests.Application.TestInfrastructure;
using RetroMediaLab.App.Functions.Localization;
using RetroMediaLab.App.Localization.Sources;
using RetroMediaLab.Chips.Common.Diagnostics;
using RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
using System.Globalization;
namespace RetroMediaLab.Tests.Interface.Localization;
[Collection("WPF")]
public class LocalizationTests(StaExecutionScenarios sta)
{
    [Fact]
    public Task SharedChipErrorsAreTranslatedWithoutChangingHardwareParameters() => sta.Run(() =>
    {
        var source = LocalizationSource.Instance;
        var culture = source.Culture;
        var uiCulture = source.UiCulture;
        try
        {
            foreach (var language in UiLanguageCatalog.Available)
            {
                var target = CultureInfo.GetCultureInfo(language.Code);
                source.SetCultures(target, target, refresh: false);
                foreach (var error in Enum.GetValues<ChipError>())
                {
                    var diagnostic = new ChipException(error, Lc8951Diagnostics.Lc8951, Lc8951Diagnostics.SerialFormat, byte.MaxValue);
                    string message = ExceptionDescriptionFunctions.Describe(diagnostic);
                    Assert.Contains(Lc8951Diagnostics.Lc8951, message);
                    Assert.Contains(Lc8951Diagnostics.SerialFormat, message);
                    Assert.DoesNotContain("{0}", message);
                    Assert.DoesNotContain("Error.Description.", message);
                    Assert.DoesNotContain(diagnostic.Message, message);
                }
            }
        }
        finally { source.SetCultures(culture, uiCulture, refresh: false); }
    });
    public static IEnumerable<object[]> Languages()=>UiLanguageCatalog.Available.Select(x=>new object[]{x.Code});
    [Theory][MemberData(nameof(Languages))]
    public Task ResourceKeysResolveAfterLanguageChange(string language)=>sta.Run(()=>LocalizedViewsScenarios.Change(language));
    [Theory] [InlineData("fr-FR")] [InlineData("de-DE")] [InlineData("ar-SA")] [InlineData("he-IL")]
    public Task LongTextAndTextDirectionPreserveCommands(string language) => sta.Run(() => LocalizedViewsScenarios.Layout(language));
}
