using System.IO;
using System.Text;
using RetroMediaLab.AudioPresentation;
using RetroMediaLab.AudioPresentation.Services;
using RetroMediaLab.App.ViewModels.Options;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Tests.Emulation.Audio;

public sealed class AudioPresentationProfileTests
{
    [Fact]
    public void EditingOneMachinePersistsOnlyItsProfile()
    {
        var files = new MemoryFiles();
        var store = new AudioPresentationProfileStore("profiles", files, action => { action(); return Task.CompletedTask; });
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var editor = new AudioPresentationOptionsModel(store.Get("sega", first), profile =>
        {
            store.Set("sega", first, profile);
            store.Save("sega", first);
        });
        editor.Enabled = true;
        editor.LowGain = 25;
        editor.MidGain = 70;
        Assert.Equal(25, store.Get("sega", first).LowGain);
        Assert.Equal(new AudioPresentationProfile(), store.Get("sega", second));
        Assert.Equal(new AudioPresentationProfile(), store.Get("other", first));
        var reopened = new AudioPresentationProfileStore("profiles", files);
        Assert.Equal(store.Get("sega", first), reopened.Get("sega", first));
        store.Copy("sega", first, second);
        editor.LowGain = 40;
        Assert.Equal(25, store.Get("sega", second).LowGain);
        store.Delete("sega", first);
        Assert.False(store.Get("sega", first).EqualizerEnabled);
        Assert.True(store.Get("sega", second).EqualizerEnabled);
    }

    [Fact]
    public void OutputsOwnTheirFilterHistoryAndLiveSettings()
    {
        var firstSettings = new AudioPresentationProfile(true, 25, 70, 90);
        var secondSettings = new AudioPresentationProfile(true, 80, 40, 60);
        using var first = new PresentedAudioOutput(new AudioEqualizerTests.Output(), true, () => firstSettings.ToSettings());
        using var second = new PresentedAudioOutput(new AudioEqualizerTests.Output(), true, () => secondSettings.ToSettings());
        using var reference = new PresentedAudioOutput(new AudioEqualizerTests.Output(), true);
        reference.Configure(secondSettings.ToSettings());
        short[] samples = [32000, -31000, 7000, 17000, -23000, 12000];
        first.ProcessSamples(samples, 44100, EmulationAudioChannelLayout.Stereo, null);
        firstSettings = firstSettings with { LowGain = 10 };
        Assert.Equal(reference.ProcessSamples(samples, 44100, EmulationAudioChannelLayout.Stereo, null).ToArray(),
            second.ProcessSamples(samples, 44100, EmulationAudioChannelLayout.Stereo, null).ToArray());
        firstSettings = firstSettings with { EqualizerEnabled = false };
        Assert.False(first.HasActiveEqualizer);
        Assert.True(second.HasActiveEqualizer);
    }

    [Fact]
    public void ProfileKeepsAmplificationAndClampsOnlyOutsideZeroToTwoHundred()
    {
        Assert.Equal(new AudioPresentationProfile(true, 200, 180, 0),
            new AudioPresentationProfile(true, 250, 180, -10).Normalize());
        var model = new AudioPresentationOptionsModel(new(), _ => { });
        model.LowGain = 180;
        model.MidGain = 300;
        Assert.Equal(180, model.LowGain);
        Assert.Equal(200, model.MidGain);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExplicitDisabledProfileNeverFallsBackToModuleEq(bool mono)
    {
        using var output = new PresentedAudioOutput(new AudioEqualizerTests.Output(), true);
        output.Configure(new AudioPresentationProfile().ToSettings());
        short[] samples = [30000, -10000, 7000, 17000];
        var actual = output.ProcessSamples(samples, 44100, EmulationAudioChannelLayout.Stereo,
            new(0, 0, 0, MixStereoToMono: mono)).ToArray();
        Assert.Equal(mono ? new short[] { 10000, 10000, 12000, 12000 } : samples, actual);
        Assert.False(output.HasActiveEqualizer);
        // No explicit owner profile: preserve the historical module-controlled path.
        using var legacy = new PresentedAudioOutput(new AudioEqualizerTests.Output(), true);
        Assert.Equal(new short[samples.Length], legacy.ProcessSamples(samples, 44100,
            EmulationAudioChannelLayout.Stereo, new(0, 0, 0)).ToArray());
    }

    internal sealed class MemoryFiles : IAudioProfileFiles
    {
        private readonly Dictionary<string, string> _files = [];
        public bool Exists(string path) => _files.ContainsKey(path);
        public string Read(string path) => _files[path];
        public void Delete(string path) => _files.Remove(path);
        public void WriteAtomically(string path, Action<Stream> write)
        {
            using var stream = new MemoryStream();
            write(stream);
            _files[path] = Encoding.UTF8.GetString(stream.ToArray());
        }
    }
}
