using System.Net.Http;
using System.Text.Json;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Interfaces;

namespace RetroMediaLab.Tests.Emulation.ControllerInput;

public sealed class PeripheralBindingProfilePersistenceTests
{
    [Theory]
    [InlineData("Acorn")]
    [InlineData("Amstrad")]
    [InlineData("Apple")]
    [InlineData("Atari")]
    [InlineData("Bandai")]
    [InlineData("Coleco")]
    [InlineData("Commodore")]
    [InlineData("Epoch")]
    [InlineData("Example")]
    [InlineData("Fairchild")]
    [InlineData("Mattel")]
    [InlineData("Microsoft")]
    [InlineData("Nec")]
    [InlineData("Nintendo")]
    [InlineData("Panasonic")]
    [InlineData("Philips")]
    [InlineData("Sega")]
    [InlineData("Sharp")]
    [InlineData("Sinclair")]
    [InlineData("Snk")]
    [InlineData("Sony")]
    [InlineData("Thomson")]
    [InlineData("Watara")]
    [InlineData("Wenquxing")]
    public void ModulePreservesArchivedProfilesThroughConfigurationJson(string family)
    {
        using var http = new HttpClient();
        var context = new EmulationModuleContext("unused", "unused", http);
        IEmulationModuleFactory factory = family switch
        {
            "Acorn" => new RetroMediaLab.Emulation.Acorn.Modules.AcornEmulationModuleFactory(),
            "Amstrad" => new RetroMediaLab.Emulation.Amstrad.Modules.AmstradEmulationModuleFactory(),
            "Apple" => new RetroMediaLab.Emulation.Apple.Modules.AppleEmulationModuleFactory(),
            "Atari" => new RetroMediaLab.Emulation.Atari.Modules.AtariEmulationModuleFactory(),
            "Bandai" => new RetroMediaLab.Emulation.Bandai.Modules.BandaiEmulationModuleFactory(),
            "Coleco" => new RetroMediaLab.Emulation.Coleco.Modules.ColecoEmulationModuleFactory(),
            "Commodore" => new RetroMediaLab.Emulation.Commodore.Modules.CommodoreEmulationModuleFactory(),
            "Epoch" => new RetroMediaLab.Emulation.Epoch.Modules.EpochEmulationModuleFactory(),
            "Example" => new RetroMediaLab.Emulation.Example.Modules.ExampleModuleFactory(),
            "Fairchild" => new RetroMediaLab.Emulation.Fairchild.Modules.FairchildEmulationModuleFactory(),
            "Mattel" => new RetroMediaLab.Emulation.Mattel.Modules.MattelEmulationModuleFactory(),
            "Microsoft" => new RetroMediaLab.Emulation.Microsoft.Modules.MicrosoftEmulationModuleFactory(),
            "Nec" => new RetroMediaLab.Emulation.Nec.Modules.NecEmulationModuleFactory(),
            "Nintendo" => new RetroMediaLab.Emulation.Nintendo.Modules.NintendoEmulationModuleFactory(),
            "Panasonic" => new RetroMediaLab.Emulation.Panasonic.Modules.PanasonicEmulationModuleFactory(),
            "Philips" => new RetroMediaLab.Emulation.Philips.Modules.PhilipsEmulationModuleFactory(),
            "Sega" => new RetroMediaLab.Emulation.Sega.Modules.SegaEmulationModuleFactory(),
            "Sharp" => new RetroMediaLab.Emulation.Sharp.Modules.SharpEmulationModuleFactory(),
            "Sinclair" => new RetroMediaLab.Emulation.Sinclair.Modules.SinclairEmulationModuleFactory(),
            "Snk" => new RetroMediaLab.Emulation.Snk.Modules.SnkEmulationModuleFactory(),
            "Sony" => new RetroMediaLab.Emulation.Sony.Modules.SonyEmulationModuleFactory(),
            "Thomson" => new RetroMediaLab.Emulation.Thomson.Modules.ThomsonEmulationModuleFactory(),
            "Watara" => new RetroMediaLab.Emulation.Watara.Modules.WataraEmulationModuleFactory(),
            "Wenquxing" => new RetroMediaLab.Emulation.Wenquxing.Modules.WenquxingEmulationModuleFactory(),
            _ => throw new ArgumentOutOfRangeException(nameof(family))
        };
        var module = factory.Create(context);
        var manager = Assert.IsAssignableFrom<IEmulationInputSettingsManager>(module);
        int checkedPorts = 0;
        foreach (var machine in module.Machines)
        {
            var configuration = module.CreateConfiguration(machine.Id);
            var settings = manager.DescribeInputSettings(configuration);
            if (settings.ControllerPorts.Count == 0) continue;
            var expected = settings.ControllerPorts.Select(port => port with
            {
                BindingProfiles = [new EmulationControllerBindingProfile(port.SelectedControllerId, port.VisualId,
                    new Dictionary<string, string> { ["saved-only"] = "Keyboard:F8" })]
            }).ToArray();
            var changed = manager.ApplyInputSettings(configuration, settings with { ControllerPorts = expected });
            var restored = (IEmulationConfiguration)JsonSerializer.Deserialize(
                JsonSerializer.Serialize(changed, changed.GetType()), changed.GetType())!;
            var actual = manager.DescribeInputSettings(restored);
            foreach (var port in expected)
            {
                var result = Assert.Single(actual.ControllerPorts, candidate => candidate.Number == port.Number);
                var profile = Assert.Single(result.BindingProfiles);
                Assert.Equal(port.SelectedControllerId, profile.ControllerId);
                Assert.Equal(port.VisualId, profile.VisualId);
                Assert.Equal("Keyboard:F8", profile.Values["saved-only"]);
                Assert.DoesNotContain("saved-only", result.Bindings.Values.Keys);
                checkedPorts++;
            }
        }
        if (family == "Wenquxing") Assert.Equal(0, checkedPorts);
        else Assert.True(checkedPorts > 0, family + " did not expose a controller port");
    }
}
