using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Contracts;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Enums;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Contracts;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Enums;
using MitsubishiFamily = RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Services.M5881x;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Factories;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Services;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Functions;
using NativeEngine = RetroMediaLab.Emulation.Nintendo.Common.Services.Engine;
using NativeConfiguration = RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Contracts.MachineConfiguration;
using ConfigurationConstants = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Constants.ColorTvGame6ConfigurationConstants;
using NativeInputSettings = RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Functions.InputSettingsFunctions;

namespace RetroMediaLab.Tests.Emulation.Nintendo.NintendoEmu;

public sealed class ColorTvGame6BoardTests
{
    [Fact]
    public void RmlDiscoversTheNativeAdapterAndOnlyExposesChipSelectionAsASetting()
    {
        var engine = new NativeEngine();
        var configuration = (NativeConfiguration)engine.CreateConfiguration(ConfigurationConstants.Model);
        Assert.Equal("nintendoemu", configuration.EmulatorId);
        var factory = new NintendoEmuMachineFactory();
        var fields = factory.DescribeSettings(configuration).SelectMany(block => block.Fields).ToArray();
        var chip = Assert.Single(fields);
        Assert.Equal(EmulationMachineTab.Cpu, chip.Tab);
        Assert.Equal(ConfigurationConstants.Revision, chip.Id);
        Assert.True(chip.UseRadioButtons);
        Assert.True(chip.RequiresRestart);
    }

    [Fact]
    public void MappedButtonsChangeSwitchesOncePerPressAndTheCorePublishesSdkOutputs()
    {
        var factory = new NintendoEmuMachineFactory();
        var configuration = (NativeConfiguration)new NativeEngine().CreateConfiguration(ConfigurationConstants.Model);
        using var core = new EmulatorCore(configuration.Model);
        core.Initialize(configuration, string.Empty);
        var physical = EmulationInputSnapshot.Empty with { Keys = new HashSet<EmulationKey> { EmulationKey.F1, EmulationKey.F2, EmulationKey.Return } };
        core.SetInput(factory.MapInput(physical, configuration));
        for (var frame = 0; frame < 5; frame++) core.RunFrame();
        Assert.Equal(ConfigurationConstants.Tennis, core.Options.Single(option => option.Key == ConfigurationConstants.Game).CurrentValue);
        Assert.Equal(bool.TrueString, core.Options.Single(option => option.Key == ConfigurationConstants.Doubles).CurrentValue);
        Assert.NotNull(core.LatestVideoFrame);
        Assert.NotNull(core.LatestAudioChunk);
        Assert.True(core.TryDequeueAudio(out var audio));
        Assert.NotNull(audio);
        core.SetInput(factory.MapInput(EmulationInputSnapshot.Empty, configuration));
        core.RunFrame();
        core.SetInput(factory.MapInput(physical, configuration));
        core.RunFrame();
        Assert.Equal(ConfigurationConstants.Hockey, core.Options.Single(option => option.Key == ConfigurationConstants.Game).CurrentValue);
        Assert.Equal(bool.FalseString, core.Options.Single(option => option.Key == ConfigurationConstants.Doubles).CurrentValue);
        core.Stop();
        core.Initialize(configuration, string.Empty);
        core.RunFrame();
        Assert.False(core.ShutdownRequested);
        Assert.NotNull(core.LatestVideoFrame);
    }

    [Fact]
    public void EachPlayerKeepsIndependentEditableBindingsAndSharesTheArtwork()
    {
        var configuration = ColorTvGame6InputFunctions.Prepare((NativeConfiguration)new NativeEngine().CreateConfiguration(ConfigurationConstants.Model));
        var bindings = configuration.Input!.Controllers!;
        Assert.Equal("Keyboard:W", bindings.Single(item => item.Port == 0).Mappings!["Up"]);
        Assert.Equal("Keyboard:Up", bindings.Single(item => item.Port == 1).Mappings!["Up"]);
        Assert.NotEqual(bindings[0].VisualId, bindings[1].VisualId);
        var changed = bindings.Select(binding => binding.Port == 1
            ? binding with { Mappings = new Dictionary<string, string> { ["Up"] = "Keyboard:Z" } } : binding).ToArray();
        configuration = configuration with { Input = configuration.Input with { Controllers = changed } };
        var mapped = ColorTvGame6InputFunctions.Map(EmulationInputSnapshot.Empty with { Keys = new HashSet<EmulationKey> { EmulationKey.Z } }, configuration);
        Assert.Equal(0u, mapped.Controllers[0].Buttons);
        Assert.Equal(1u << 4, mapped.Controllers[1].Buttons);
        Assert.Equal("Keyboard:Z", ColorTvGame6InputFunctions.Prepare(configuration).Input!.Controllers![1].Mappings!["Up"]);
        var tabs = NativeInputSettings.Describe(configuration).ControllerPorts;
        Assert.Equal(new[] { "Options", "Pad 1", "Pad 2" }, tabs.Select(tab => tab.DisplayName));
        Assert.Equal(6, tabs[0].Bindings.Definitions.Count);
        Assert.All(tabs.Skip(1), tab => Assert.Equal(2, tab.Bindings.Definitions.Count));
        Assert.All(tabs.Skip(1), tab => Assert.DoesNotContain(tab.Bindings.Definitions, definition => definition.Id == "Reset"));
    }

    [Fact]
    public void AnalogPaddleMappingPreservesTheMagnitudeAndTheNeutralPosition()
    {
        var configuration = ColorTvGame6InputFunctions.Prepare((NativeConfiguration)new NativeEngine().CreateConfiguration(ConfigurationConstants.Model));
        var bindings = configuration.Input!.Controllers!.Select(binding => binding.Port == 0
            ? binding with { Mappings = new Dictionary<string, string>
                { ["Up"] = "Controller:LeftStickLeft", ["Down"] = "Controller:LeftStickRight" } } : binding).ToArray();
        configuration = configuration with { Input = configuration.Input with { Controllers = bindings } };
        var physical = EmulationInputSnapshot.Empty with
        {
            Controllers = [EmulationControllerState.Empty with { LeftX = 16000 }]
        };
        var mapped = ColorTvGame6InputFunctions.Map(physical, configuration);
        Assert.InRange(mapped.Controllers[0].LeftY, (short)15000, (short)17000);
        Assert.True(mapped.Controllers[0].Controls.ContainsKey("paddle-axis"));
        mapped = ColorTvGame6InputFunctions.Map(physical with { Controllers = [EmulationControllerState.Empty] }, configuration);
        Assert.Equal(0, mapped.Controllers[0].LeftY);
        Assert.True(mapped.Controllers[0].Controls.ContainsKey("paddle-axis"));
        Assert.All(ColorTvGame6InputFunctions.Definitions(0), definition => Assert.NotNull(definition.OppositeDirectionId));
    }

    [Theory]
    [InlineData(0, M5881xVariant.M58815P)]
    [InlineData(1, M5881xVariant.M58816P)]
    public void BoardRoutesInputsAndOutputsThroughTheSelectedFamilyModel(int revisionValue, M5881xVariant variant)
    {
        var revision = (ColorTvGame6Revision)revisionValue;
        var board = new ColorTvGame6Board(revision, 17);
        var chip = new MitsubishiFamily(variant, 17);
        var switches = new M5881xSwitches(M5881xGame.Hockey, true, true, false, true);
        var input = new ColorTvGame6Input(switches, true, 1, -1, 16000, 48000);
        board.SetInput(input);
        chip.SetInput(new(switches, true, 1, -1, 16000, 48000));
        board.RunFrame();
        chip.RunFrame();
        board.SetInput(input with { ResetPressed = false });
        chip.SetInput(new(switches, false, 1, -1, 16000, 48000));
        for (var frame = 0; frame < 300; frame++)
        {
            board.RunFrame();
            chip.RunFrame();
            Assert.True(board.Video.Span.SequenceEqual(chip.Video.Span));
            Assert.True(board.Audio.Span.SequenceEqual(chip.Audio.Span));
        }
        Assert.Equal(chip.Width, board.Width);
        Assert.Equal(chip.Height, board.Height);
        Assert.Equal(chip.SampleRate, board.SampleRate);
        Assert.Equal(chip.FramesPerSecond, board.FramesPerSecond);
        board.Reset();
        chip.Reset();
        Assert.True(board.Video.Span.SequenceEqual(chip.Video.Span));
    }

    [Theory]
    [InlineData(0, M5881xGame.Volleyball, false)]
    [InlineData(0, M5881xGame.Volleyball, true)]
    [InlineData(0, M5881xGame.Tennis, false)]
    [InlineData(0, M5881xGame.Tennis, true)]
    [InlineData(0, M5881xGame.Hockey, false)]
    [InlineData(0, M5881xGame.Hockey, true)]
    [InlineData(1, M5881xGame.Volleyball, false)]
    [InlineData(1, M5881xGame.Volleyball, true)]
    [InlineData(1, M5881xGame.Tennis, false)]
    [InlineData(1, M5881xGame.Tennis, true)]
    [InlineData(1, M5881xGame.Hockey, false)]
    [InlineData(1, M5881xGame.Hockey, true)]
    public void CompleteBoardRunsEachGameVariantWithVideoAndSound(int revisionValue, M5881xGame game, bool doubles)
    {
        var board = new ColorTvGame6Board((ColorTvGame6Revision)revisionValue, 17);
        var input = new ColorTvGame6Input(new(game, doubles, false, false, false), true, 0, 0, 32768, 32768);
        board.SetInput(input);
        board.RunFrame();
        var initial = board.Video.ToArray();
        board.SetInput(input with { ResetPressed = false });
        var soundProduced = false;
        for (var frame = 0; frame < 600; frame++)
        {
            board.RunFrame();
            Assert.Equal(735, board.Audio.Length);
            soundProduced |= board.Audio.Span.ContainsAnyExcept((short)0);
        }
        Assert.False(initial.AsSpan().SequenceEqual(board.Video.Span));
        Assert.True(soundProduced);
        Assert.Equal(320 * 240 * 4, board.Video.Length);
        for (var offset = 3; offset < board.Video.Length; offset += 4)
            Assert.Equal(byte.MaxValue, board.Video.Span[offset]);
    }
}
