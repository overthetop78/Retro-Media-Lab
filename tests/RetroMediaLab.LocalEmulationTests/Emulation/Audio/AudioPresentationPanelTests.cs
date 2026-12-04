using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using RetroMediaLab.App.ViewModels.Options;
using RetroMediaLab.App.Views.Controls.Options;
using RetroMediaLab.AudioPresentation;
using RetroMediaLab.AudioPresentation.Services;
using RetroMediaLab.Tests.Application.TestInfrastructure;

namespace RetroMediaLab.Tests.Emulation.Audio;

[Collection("WPF")]
public sealed class AudioPresentationPanelTests(StaExecutionScenarios sta)
{
    [Fact]
    public Task ActualBindingsPersistAmplificationOnlyForSelectedMachine() => sta.RunAsync(async () =>
    {
        var files = new AudioPresentationProfileTests.MemoryFiles();
        var store = new AudioPresentationProfileStore("profiles", files);
        var id = Guid.NewGuid();
        var other = Guid.NewGuid();
        using var panel = new OptionsAudioSection
        {
            DataContext = new AudioPresentationOptionsModel(store.Get("sega", id), profile =>
            {
                store.Set("sega", id, profile);
                store.Save("sega", id);
            })
        };
        var window = new Window { Content = panel, Width = 600, Height = 500, ShowInTaskbar = false };
        try
        {
            window.Show();
            await Dispatcher.Yield(DispatcherPriority.DataBind);
            var enabled = (CheckBox)panel.FindName("EnableEqualizer");
            enabled.SetCurrentValue(ToggleButton.IsCheckedProperty, true);
            enabled.GetBindingExpression(ToggleButton.IsCheckedProperty)!.UpdateSource();
            foreach (var name in new[] { "LowGainSlider", "MidGainSlider", "HighGainSlider" })
            {
                var slider = (Slider)panel.FindName(name);
                Assert.Equal(200, slider.Maximum);
                Assert.Equal(100, slider.Value);
                slider.SetCurrentValue(RangeBase.ValueProperty, 180d);
                slider.GetBindingExpression(RangeBase.ValueProperty)!.UpdateSource();
            }
            var reopened = new AudioPresentationProfileStore("profiles", files);
            Assert.Equal(new AudioPresentationProfile(true, 180, 180, 180), reopened.Get("sega", id));
            Assert.Equal(new AudioPresentationProfile(), reopened.Get("sega", other));
            enabled.SetCurrentValue(ToggleButton.IsCheckedProperty, false);
            enabled.GetBindingExpression(ToggleButton.IsCheckedProperty)!.UpdateSource();
            Assert.False(store.Get("sega", id).EqualizerEnabled);
        }
        finally
        {
            window.Content = null;
            window.Close();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.False(window.IsVisible);
        }
    });
}
