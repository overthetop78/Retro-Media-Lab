using System.Reflection;
using RetroMediaLab.AudioPresentation;
using RetroMediaLab.AudioPresentation.Filters;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Contracts;
using SegaMachine = RetroMediaLab.Emulation.Sega.Common.Services.Machine;
using SegaCore = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services.ManagedCore;

namespace RetroMediaLab.Tests.Emulation.Audio;

public sealed class AudioEqualizerTests
{
    private static readonly short[] Input = [32000, -31000, 7000, 17000, -23000, 12000, 400, -900, 0, 0];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CommonOutputPreservesEqualizationClippingMonoAndVolumeOrder(bool mono)
    {
        using var output = new Output();
        using var presentation = new PresentedAudioOutput(output);
        using var controller = EmulationSdk.CreateAudioOutputController(presentation);
        var settings = new AudioEqualizerSettings(180, 35, 75, MixStereoToMono: mono);
        controller.SetEqualizer(settings);
        controller.SetVolume(.5f);
        short[] original = (short[])Input.Clone();
        controller.Write(new(Input, 44100, Input.Length / 2, 1, TimeSpan.Zero));
        short[] expected = LegacyStereo(Input, settings);
        for (int i = 0; i < expected.Length; i++) expected[i] = (short)MathF.Round(expected[i] * .5f);
        Assert.Equal(expected, output.Samples);
        Assert.Equal(original, Input);
    }

    [Fact]
    public void ChunkBoundariesAndOtherSessionsDoNotChangeTheResult()
    {
        var settings = new AudioEqualizerSettings(30, 80, 60);
        var whole = new AudioEqualizerProcessor(); whole.Configure(settings);
        short[] expected = whole.Process(Input, 44100, 2).ToArray();
        var split = new AudioEqualizerProcessor(); split.Configure(settings);
        short[] first = split.Process(Input.AsSpan(0, 4), 44100, 2).ToArray();
        var unrelated = new AudioEqualizerProcessor(); unrelated.Configure(settings);
        unrelated.Process(Input, 44100, 2);
        short[] second = split.Process(Input.AsSpan(4), 44100, 2).ToArray();
        Assert.Equal(expected, first.Concat(second));
        Assert.Equal(LegacyStereo(Input, settings), expected);
    }

    [Fact]
    public void ResetFormatChangeAndDisableKeepTheirDefinedOutput()
    {
        var settings = new AudioEqualizerSettings(20, 70, 90);
        using var output = new Output();
        using var presentation = new PresentedAudioOutput(output);
        using var controller = EmulationSdk.CreateAudioOutputController(presentation);
        controller.SetEqualizer(settings);
        var chunk = new AudioChunk(Input, 44100, Input.Length / 2, 1, TimeSpan.Zero);
        controller.Write(chunk);
        short[] first = output.Samples;
        controller.Write(chunk);
        controller.Reset();
        controller.Write(chunk);
        Assert.Equal(first, output.Samples);
        controller.Write(chunk with { SampleRate = 48000 });
        controller.Write(chunk);
        Assert.Equal(first, output.Samples);
        controller.SetEqualizer(null);
        controller.Write(chunk);
        Assert.Equal(Input, output.Samples);
    }

    [Fact]
    public void AdditionalChannelsHaveIndependentFilterState()
    {
        var processor = new AudioEqualizerProcessor();
        processor.Configure(new(20, 60, 90));
        short[] samples = [32000, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
        var actual = processor.Process(samples, 48000, 6).ToArray();
        Assert.NotEqual(0, actual[0]);
        for (int i = 0; i < actual.Length; i++)
            if (i % 6 != 0) Assert.Equal(0, actual[i]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MutingDoesNotFreezeTheFilterHistory(bool configuredByHost)
    {
        var settings = new AudioEqualizerSettings(20, 60, 90);
        var reference = new AudioEqualizerProcessor(); reference.Configure(settings);
        using var output = new Output();
        using var presentation = new PresentedAudioOutput(output);
        using var controller = EmulationSdk.CreateAudioOutputController(presentation);
        if (configuredByHost) presentation.Configure(new(settings));
        else controller.SetEqualizer(settings);
        var chunk = new AudioChunk(Input, 44100, Input.Length / 2, 1, TimeSpan.Zero);
        controller.Write(chunk); reference.Process(Input, 44100, 2);
        controller.SetMuted(true);
        controller.Write(chunk); reference.Process(Input, 44100, 2);
        controller.SetMuted(false);
        controller.Write(chunk);
        Assert.Equal(reference.Process(Input, 44100, 2).ToArray(), output.Samples);
    }

    [Theory]
    [InlineData("segaemu", "segaemu_")]
    [InlineData("genesisplusgxcs", "genesis_plus_gx_")]
    public async Task LegacyAdapterOptionsConfigureTheCommonOutput(string emulator, string prefix)
    {
        using var output = new Output();
        var configuration = new MachineConfiguration("MegaDrive", emulator, new Dictionary<string, string>
        {
            [prefix + "audio_filter"] = "EQ", [prefix + "audio_eq_low"] = "25",
            [prefix + "audio_eq_mid"] = "70", [prefix + "audio_eq_high"] = "90",
            [prefix + "sound_output"] = "mono"
        });
        using var presentation = new PresentedAudioOutput(output);
        var core = new SegaCore();
        SegaMachine? machine = null;
        try
        {
            machine = new(Guid.NewGuid(), configuration, core, [], "", presentation, deleteSession: _ => { },
                runtimePolicy: emulator == "segaemu"
                    ? new RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Factories.MachineFactory()
                    : new RetroMediaLab.Emulation.Sega.Emulators.GenesisPlusGXCS.Factories.MachineFactory());
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(SegaMachine).GetMethod("ConfigureAudioEqualizer", flags)!.Invoke(machine, null);
            var audio = (RetroMediaLab.Emulation.Sega.Common.Services.AudioOutputController)
                typeof(SegaMachine).GetField("_audio", flags)!.GetValue(machine)!;
            audio.Write(new(Input, 44100, Input.Length / 2, 1, TimeSpan.Zero));
            Assert.Equal(LegacyStereo(Input, new(25, 70, 90, MixStereoToMono: true)), output.Samples);
            Assert.Equal("25", machine.Configuration.Options![prefix + "audio_eq_low"]);
        }
        finally
        {
            if (machine is not null) await machine.DisposeAsync();
            else core.Dispose();
        }
    }

    [Fact]
    public void EqualizerIsNotSilentlyLostOnAPlainHostOutput()
    {
        using var output = new Output();
        using var controller = EmulationSdk.CreateAudioOutputController(output);
        controller.SetEqualizer(new(25, 70, 90, MixStereoToMono: true));
        Assert.Throws<NotSupportedException>(() =>
            controller.Write(new(Input, 44100, Input.Length / 2, 1, TimeSpan.Zero)));
        Assert.Empty(output.Samples);
    }

    [Fact]
    public void MutedOutputWithoutEqualizerDoesNotProcessOrChangeTheDeviceFormat()
    {
        using var output = new ProcessingProbe();
        using var controller = EmulationSdk.CreateAudioOutputController(output);
        controller.Start(44100);
        controller.SetMuted(true);
        controller.Write(new(Input, 48000, Input.Length / 2, 1, TimeSpan.Zero));
        Assert.Equal(0, output.ProcessCalls);
        Assert.Equal(0, output.Writes);
        Assert.Equal(0, output.Stops);
        Assert.Equal(1, output.Starts);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HostEqualizerIsIndependentAndOverridesLegacyGains(bool legacyMono)
    {
        using var output = new Output();
        using var presentation = new PresentedAudioOutput(output);
        var selected = new AudioEqualizerSettings(40, 130, 80);
        presentation.Configure(new(selected));
        using var controller = EmulationSdk.CreateAudioOutputController(presentation);
        controller.SetEqualizer(new(180, 20, 10, MixStereoToMono: legacyMono));
        controller.Write(new(Input, 44100, Input.Length / 2, 1, TimeSpan.Zero));
        Assert.Equal(LegacyStereo(Input, selected with { MixStereoToMono = legacyMono }), output.Samples);
    }

    [Theory]
    [InlineData(EmulationAudioChannelLayout.Mono)]
    [InlineData(EmulationAudioChannelLayout.Stereo)]
    [InlineData(EmulationAudioChannelLayout.Surround51)]
    public void HostEqualizerNeedsNoMachineOrModuleOptions(EmulationAudioChannelLayout layout)
    {
        int channels = System.Numerics.BitOperations.PopCount((uint)layout);
        short[] input = Enumerable.Range(0, channels * 20).Select(i => (short)(i * 170 - 5000)).ToArray();
        var settings = new AudioEqualizerSettings(25, 70, 90);
        var reference = new AudioEqualizerProcessor(); reference.Configure(settings);
        using var output = new Output();
        using var presentation = new PresentedAudioOutput(output);
        presentation.Configure(new(settings));
        using var controller = EmulationSdk.CreateAudioOutputController(presentation);
        controller.Write(new(input, 44100, 20, 1, TimeSpan.Zero, layout));
        Assert.Equal(reference.Process(input, 44100, channels).ToArray(), output.Samples);
    }

    // Same sequence as the former SoundUnit: independent channels, clipping, then optional mono.
    internal static short[] LegacyStereo(short[] input, AudioEqualizerSettings settings)
    {
        ThreeBandEqualizer left = default, right = default;
        left.Initialize(settings.LowFrequency, settings.HighFrequency, 44100);
        right.Initialize(settings.LowFrequency, settings.HighFrequency, 44100);
        left.LowGain = right.LowGain = settings.LowGain / 100.0;
        left.MidGain = right.MidGain = settings.MidGain / 100.0;
        left.HighGain = right.HighGain = settings.HighGain / 100.0;
        short[] result = new short[input.Length];
        for (int i = 0; i < input.Length; i += 2)
        {
            result[i] = (short)Math.Clamp((int)left.Process(input[i]), short.MinValue, short.MaxValue);
            result[i + 1] = (short)Math.Clamp((int)right.Process(input[i + 1]), short.MinValue, short.MaxValue);
            if (settings.MixStereoToMono) result[i] = result[i + 1] = (short)((result[i] + result[i + 1]) / 2);
        }
        return result;
    }

    internal sealed class Output : IMultichannelAudioOutput
    {
        internal short[] Samples = [];
        public void Start(int sampleRate) { }
        public void Start(int sampleRate, EmulationAudioChannelLayout layout) { }
        public void Write(ReadOnlySpan<short> samples) => Samples = samples.ToArray();
        public void Flush() { }
        public void Stop() { }
        public void Dispose() { }
    }

    private sealed class ProcessingProbe : IAudioProcessingOutput
    {
        internal int ProcessCalls, Writes, Starts, Stops;
        public ReadOnlySpan<short> ProcessSamples(ReadOnlySpan<short> samples, int sampleRate,
            EmulationAudioChannelLayout channelLayout, AudioEqualizerSettings? equalizer)
        {
            ProcessCalls++;
            return samples;
        }
        public void ResetProcessing() { }
        public void Start(int sampleRate) => Starts++;
        public void Write(ReadOnlySpan<short> samples) => Writes++;
        public void Flush() { }
        public void Stop() => Stops++;
        public void Dispose() { }
    }
}
