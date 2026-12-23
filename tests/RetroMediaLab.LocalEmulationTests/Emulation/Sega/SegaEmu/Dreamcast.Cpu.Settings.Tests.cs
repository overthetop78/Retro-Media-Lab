using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Factories;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Contracts;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

namespace RetroMediaLab.Tests.Emulation.Sega.SegaEmu;

public sealed class DreamcastCpuSettingsTests
{
    [Theory]
    [InlineData("pal", 2)]
    [InlineData("ntsc-u", 1)]
    [InlineData("ntsc-j", 0)]
    [InlineData("auto", 3)]
    public void DreamcastReceivesTheSelectedConsoleRegion(string selected, int expected) =>
        Assert.Equal(expected, ManagedCore.DreamcastRegion(selected));

    [Fact]
    public void CpuRatioHasSixVisibleRadioChoicesAndDefaultsToEight()
    {
        var factory = new MachineFactory();
        var configuration = new MachineConfiguration(ModelConstants.Dreamcast, "segaemu");
        var ratio = factory.DescribeSettings(configuration).SelectMany(block => block.Fields)
            .Single(field => field.Id == OptionConstants.DreamcastCpuCycleRatioKey);

        Assert.True(ratio.UseRadioButtons);
        Assert.Equal("8", ratio.Value);
        Assert.Equal(new[] { "1", "2", "4", "8", "16", "32" },
            ratio.Choices!.Select(choice => choice.InvariantDisplayValue));
        Assert.All(ratio.Choices!, choice => Assert.Equal(choice.Id, choice.InvariantDisplayValue));
    }

    [Fact]
    public void AudioDspDefaultsToInterpreterAndAudioChoicesUseRadios()
    {
        var factory = new MachineFactory();
        var configuration = new MachineConfiguration(ModelConstants.Dreamcast, "segaemu");
        var fields = factory.DescribeSettings(configuration).SelectMany(block => block.Fields)
            .ToDictionary(field => field.Id);
        var dsp = fields[OptionConstants.DreamcastDspKey];

        Assert.Equal(OptionConstants.Interpreter, dsp.Value);
        Assert.True(dsp.UseRadioButtons);
        Assert.True(fields[OptionConstants.AudioFilterKey].UseRadioButtons);
    }
}
