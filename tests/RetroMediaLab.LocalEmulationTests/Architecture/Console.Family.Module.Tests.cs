using CoreOption = RetroMediaLab.Emulation.Contracts.EmulationOption;
using CoreOptionValue = RetroMediaLab.Emulation.Contracts.EmulationOptionValue;
using System.Reflection;
using System.Net.Http;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Nec.Modules;
using RetroMediaLab.Emulation.Nintendo.Modules;
using NintendoEmulatorCatalog = RetroMediaLab.Emulation.Nintendo.Common.Dictionaries.EmulatorCatalog;
using NintendoModelConstants = RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Constants.ModelConstants;
using NintendoModelCatalog = RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Dictionaries.ModelCatalog;
using NintendoSettingsConstants = RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Constants.SettingsConstants;
using RetroMediaLab.Emulation.Sega.Modules;
using RetroMediaLab.Emulation.Sega.Common.Dictionaries;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Contracts;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Dictionaries;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Enums;
using RetroMediaLab.Emulation.Sega.Emulators.Common.Interop.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.Common.Interop.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.Common.Interop.Services;
using RetroMediaLab.Emulation.Sega.Emulators.Common.Interop.Functions;
using FlycastExternalCore = RetroMediaLab.Emulation.Sega.Emulators.Common.Interop.Services.ExternalCore;
using FlycastExternalCoreConstants = RetroMediaLab.Emulation.Sega.Emulators.Common.Interop.Constants.ExternalCoreConstants;
using YabauseExternalCore = RetroMediaLab.Emulation.Sega.Emulators.Common.Interop.Services.ExternalCore;
using YabauseExternalCoreConstants = RetroMediaLab.Emulation.Sega.Emulators.Common.Interop.Constants.ExternalCoreConstants;
using RetroMediaLab.Emulation.Sony.Modules;
using SonyEmulatorCatalog = RetroMediaLab.Emulation.Sony.Common.Dictionaries.EmulatorCatalog;
using SonyModelCatalog = RetroMediaLab.Emulation.Sony.Common.Machines.Common.Dictionaries.ModelCatalog;
using RetroMediaLab.Emulation.Microsoft.Modules;

namespace RetroMediaLab.Tests.Architecture;

public sealed class ConsoleFamilyModuleTests
{
    [Fact]
    public void ConsoleFamilyModulesExposeCommonCompositionAndContracts()
    {
        var root = RepositoryRoot();
        var projects = Directory.EnumerateDirectories(Path.Combine(root, "src"), "RetroMediaLab.Emulation.*")
            .Where(directory => File.Exists(Path.Combine(directory, "module.json")));
        foreach (var project in projects)
        {
            var family = Path.GetFileName(project)["RetroMediaLab.Emulation.".Length..];
            var files = CommonFiles(root, family);
            Assert.Contains(Path.Combine("Interfaces", "IEmulatorAdapter.cs"), files);
            _ = EmulationArchitectureTests.CommonAdapter(Assembly.Load($"retromedialab.emulation.{family.ToLowerInvariant()}"), $"RetroMediaLab.Emulation.{family}");
            Assert.Contains(Path.Combine("Dictionaries", "EmulatorCatalog.cs"), files);
        }
    }

    [Theory]
    [MemberData(nameof(EmulationArchitectureTests.FamilyModules), MemberType = typeof(EmulationArchitectureTests))]
    public void ConsoleFamilyFactoriesCreateTheDeclaredModules(string family)
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-console-module-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var context = new EmulationModuleContext(root, root, http);
            var assembly = Assembly.Load($"retromedialab.emulation.{family.ToLowerInvariant()}");
            var factoryType = Assert.Single(assembly.GetTypes(), type => !type.IsAbstract && typeof(IEmulationModuleFactory).IsAssignableFrom(type));
            var factory = (IEmulationModuleFactory)Activator.CreateInstance(factoryType)!;
            var module = factory.Create(context);
            Assert.Equal(family.ToLowerInvariant(), module.Id);
            Assert.NotEmpty(module.Machines);
            foreach (var machine in module.Machines)
            {
                var configuration = module.CreateConfiguration(machine.Id);
                Assert.Equal(machine.Id, configuration.MachineId);
                Assert.NotEmpty(module.Describe(machine.Id, configuration).Blocks);
            }
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task ConsoleFamiliesExposeOptionsWithoutAnInstalledAdapter()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-console-unsupported-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var context = new EmulationModuleContext(root, root, http);
            var cases = new (IEmulationModule Module, string MachineId)[]
            {
                (new NintendoEmulationModuleFactory().Create(context), NintendoModelConstants.Switch),
                (new SonyEmulationModuleFactory().Create(context), "PsVita"),
                (new SonyEmulationModuleFactory().Create(context), "PlayStation3"),
                (new SonyEmulationModuleFactory().Create(context), "PlayStation4"),
                (new SonyEmulationModuleFactory().Create(context), "PlayStation5"),
                (new MicrosoftEmulationModuleFactory().Create(context), "Xbox")
            };

            foreach (var (module, machineId) in cases)
            {
                var configuration = module.CreateConfiguration(machineId);
                Assert.Equal(machineId, configuration.MachineId);
                Assert.NotEmpty(module.Describe(machineId, configuration).Blocks);
                var installations = await Assert.IsAssignableFrom<IEmulationEmulatorManager>(module).GetEmulatorInstallationsAsync(configuration);
                Assert.All(installations, installation => Assert.Null(installation.InstalledVersion));
            }
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void NintendoMesenSelectsNesAndFamicomDiskSystem()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-nintendo-adapter-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var context = new EmulationModuleContext(root, root, http);
            var module = new NintendoEmulationModuleFactory().Create(context);
            var nes = Assert.IsType<RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Contracts.MachineConfiguration>(module.CreateConfiguration("Nes"));
            var fds = Assert.IsType<RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Contracts.MachineConfiguration>(module.CreateConfiguration("FamicomDisk"));
            Assert.Equal("mesen", nes.EmulatorId);
            Assert.Equal("mesen", fds.EmulatorId);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void NintendoModelCatalogContainsNintendoModelsOnly()
    {
        var expected = new[]
        {
            NintendoModelConstants.GameWatch, NintendoModelConstants.Nes,
            NintendoModelConstants.FamicomDisk, NintendoModelConstants.Snes,
            NintendoModelConstants.VirtualBoy, NintendoModelConstants.Nintendo64,
            NintendoModelConstants.GameBoy, NintendoModelConstants.GameBoyColor,
            NintendoModelConstants.GameBoyAdvance, NintendoModelConstants.NintendoDs,
            NintendoModelConstants.NintendoDsi, NintendoModelConstants.PokemonMini,
            NintendoModelConstants.Nintendo3Ds, NintendoModelConstants.GameCube,
            NintendoModelConstants.Wii, NintendoModelConstants.WiiU,
            NintendoModelConstants.Switch
        };
        Assert.Equal(expected, NintendoModelCatalog.All.Select(model => model.Id));
        Assert.DoesNotContain(NintendoModelCatalog.All, model => model.BackendModel is "sg1000" or "mastersystem" or "megadrive" or "saturn" or "dreamcast");
        Assert.All(NintendoModelCatalog.All, model => Assert.False(string.IsNullOrWhiteSpace(model.BackendModel)));
    }

    [Fact]
    public void NintendoAdaptersPublishOnlyCatalogModels()
    {
        var modelIds = NintendoModelCatalog.All.Select(model => model.Id).ToHashSet(StringComparer.Ordinal);
        Assert.All(NintendoEmulatorCatalog.All, definition => Assert.All(definition.MachineIds, machineId => Assert.Contains(machineId, modelIds)));
    }

    [Fact]
    public void NintendoAdaptersCreateEveryPublishedModelConfiguration()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-nintendo-adapter-matrix-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var module = new NintendoEmulationModuleFactory().Create(new EmulationModuleContext(root, root, http));
            foreach (var definition in NintendoEmulatorCatalog.All)
            foreach (var machineId in definition.MachineIds)
            {
                var configuration = Assert.IsType<RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Contracts.MachineConfiguration>(module.CreateConfiguration(machineId));
                Assert.Equal(NintendoEmulatorCatalog.DefaultEmulator(machineId), configuration.EmulatorId);
            }
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void NintendoStorageAndHardwareSettingsMatchEachPublishedModel()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-nintendo-settings-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var module = new NintendoEmulationModuleFactory().Create(new EmulationModuleContext(root, root, http));
            var supported = NintendoModelCatalog.All.Where(model => NintendoEmulatorCatalog.All.Any(definition => definition.MachineIds.Contains(model.Id, StringComparer.Ordinal)));
            foreach (var model in supported)
            {
                var configuration = Assert.IsType<RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Contracts.MachineConfiguration>(module.CreateConfiguration(model.Id));
                var storage = Assert.IsAssignableFrom<IEmulationStorageSettingsManager>(module).DescribeStorageSettings(configuration);
                var cartridge = storage.AvailableDevices.Where(device => device.Slot == EmulationMediaSlot.Cartridge0).Select(device => device.AcceptedExtensions).SingleOrDefault();
                var optical = storage.AvailableDevices.Where(device => device.Slot == EmulationMediaSlot.Cd0).Select(device => device.AcceptedExtensions).SingleOrDefault();
                if (model.Id == NintendoModelConstants.FamicomDisk)
                {
                    var floppy = Assert.Single(storage.AvailableDevices, device => device.Slot == EmulationMediaSlot.Floppy0);
                    Assert.Equal([".fds", ".m3u"], floppy.AcceptedExtensions);
                    Assert.DoesNotContain(storage.AvailableDevices, device => device.AcceptedExtensions.Contains(".dsk"));
                }
                else if (model.Id is NintendoModelConstants.GameCube or NintendoModelConstants.Wii)
                    Assert.Equal([".cue", ".chd", ".iso", ".gcm"], optical);
                else if (model.Id == NintendoModelConstants.WiiU)
                    Assert.Contains(".rpx", optical!);
                else
                    Assert.Null(optical);
                if (model.SupportsCartridgeSlot)
                    Assert.NotNull(cartridge);
                else
                    Assert.Null(cartridge);

                var fields = module.Describe(model.Id, configuration).Blocks.SelectMany(block => block.Fields).ToArray();
                Assert.DoesNotContain(fields, field => field.Id is "configuration.videoResolution" or "configuration.videoMonitor" or "configuration.videoIntensity" or "configuration.videoCrop" or "configuration.floppySound");
                Assert.Equal(EmulationSettingsEditor.Information, fields.Single(field => field.Id == NintendoSettingsConstants.Ram).Editor);
                Assert.Equal($"{model.RamKib} KiB", fields.Single(field => field.Id == NintendoSettingsConstants.Ram).Value);
                Assert.Equal(string.Join(" / ", model.Processors), fields.Single(field => field.Id == NintendoSettingsConstants.Model + ".cpu").Value);
                Assert.Equal(model.VideoChip, fields.Single(field => field.Id == NintendoSettingsConstants.Model + ".video").Value);
                Assert.Equal(model.AudioChip, fields.Single(field => field.Id == NintendoSettingsConstants.Model + ".audio").Value);
            }
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void NintendoResourceCatalogsMatchPublishedSettings()
    {
        var root = RepositoryRoot();
        var resources = Path.Combine(root, "src", "RetroMediaLab.Emulation.Nintendo", "Resources");
        var obsolete = new HashSet<string>(StringComparer.Ordinal)
        {
            "Emulation.Nintendo.Video.Monitor",
            "Emulation.Nintendo.Video.Intensity",
            "Emulation.Nintendo.Video.Monitor.Color",
            "Emulation.Nintendo.Video.Monitor.Green",
            "Emulation.Nintendo.Video.Monitor.White",
            "Emulation.Nintendo.Help.Video.Resolution.Short",
            "Emulation.Nintendo.Help.Video.Resolution.Detailed",
            "Emulation.Nintendo.Help.Video.Monitor.Short",
            "Emulation.Nintendo.Help.Video.Monitor.Detailed",
            "Emulation.Nintendo.Help.Video.Intensity.Short",
            "Emulation.Nintendo.Help.Video.Intensity.Detailed",
            "Emulation.Nintendo.Help.Video.Crop.Short",
            "Emulation.Nintendo.Help.Video.Crop.Detailed",
            "Emulation.Nintendo.Help.Audio.FloppySound.Short",
            "Emulation.Nintendo.Help.Audio.FloppySound.Detailed"
        };
        var baseEntries = Directory.EnumerateFiles(Path.Combine(resources, "00-Base"), "*.resx").SelectMany(ResxEntries).ToDictionary(item => item.Key, item => item.Value);
        var englishEntries = Directory.EnumerateFiles(Path.Combine(resources, "en-US"), "*.resx").SelectMany(ResxEntries).ToDictionary(item => item.Key, item => item.Value);
        Assert.DoesNotContain(baseEntries.Keys, key => obsolete.Contains(key));
        Assert.DoesNotContain(englishEntries.Keys, key => obsolete.Contains(key));
        Assert.Equal("System ROM", baseEntries["Emulation.Nintendo.Firmware.Integrated"]);
        Assert.Equal("System ROM", englishEntries["Emulation.Nintendo.Firmware.Integrated"]);
        Assert.Equal("Displays the RAM provided by the selected Nintendo machine.", englishEntries["Emulation.Nintendo.Help.Memory.Ram.Detailed"]);
        Assert.DoesNotContain("Mesen", englishEntries["Emulation.Nintendo.Firmware.Integrated"], StringComparison.Ordinal);
        Assert.DoesNotContain("Mesen", englishEntries["Emulation.Nintendo.Help.Memory.Ram.Detailed"], StringComparison.Ordinal);
        Assert.DoesNotContain("Mesen", englishEntries["Emulation.Nintendo.Help.Firmware.Integrated.Short"], StringComparison.Ordinal);
        Assert.DoesNotContain("Mesen", englishEntries["Emulation.Nintendo.Help.Firmware.Integrated.Detailed"], StringComparison.Ordinal);
        var forbiddenFamilyNames = new[] { "Caprice32", "Caprice 32", "Amstrad", "GenesisPlusGX", "Sega" };
        const string namedGameBoyPaletteKey = "Emulation.Option.gambatte.gambatte_gb_palette_twb64_2.Value.TWB64 192 - SEGA Tokyo Blue";
        bool HasForeignFamilyName(string value) => forbiddenFamilyNames.Any(name =>
            System.Text.RegularExpressions.Regex.IsMatch(value,
                @"\b" + System.Text.RegularExpressions.Regex.Escape(name) + @"\b",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase
                    | System.Text.RegularExpressions.RegexOptions.CultureInvariant));
        Assert.DoesNotContain(baseEntries, entry => entry.Key != namedGameBoyPaletteKey && HasForeignFamilyName(entry.Value));
        Assert.DoesNotContain(englishEntries, entry => entry.Key != namedGameBoyPaletteKey && HasForeignFamilyName(entry.Value));
        foreach (var culture in Directory.EnumerateDirectories(resources).Where(path => !Path.GetFileName(path).Equals("00-Base", StringComparison.Ordinal) && !Path.GetFileName(path).Equals("en-US", StringComparison.Ordinal)))
        {
            var entries = Directory.EnumerateFiles(culture, "*.resx").SelectMany(ResxEntries).ToDictionary(item => item.Key, item => item.Value);
            Assert.DoesNotContain(entries.Keys, key => obsolete.Contains(key));
            Assert.DoesNotContain("Mesen", entries["Emulation.Nintendo.Firmware.Integrated"], StringComparison.Ordinal);
            Assert.Equal(englishEntries.Keys.Order(StringComparer.Ordinal), entries.Keys.Order(StringComparer.Ordinal));
            Assert.DoesNotContain(entries, entry => entry.Key != namedGameBoyPaletteKey && HasForeignFamilyName(entry.Value));
        }

        static IReadOnlyDictionary<string, string> ResxEntries(string path)
        {
            var document = new XmlDocument();
            document.Load(path);
            return document.SelectNodes("/root/data")!.Cast<XmlElement>().ToDictionary(element => element.GetAttribute("name"), element => element.SelectSingleNode("value")?.InnerText ?? string.Empty, StringComparer.Ordinal);
        }
    }

    [Fact]
    public void SonyResourceCatalogsUseCommonCategoriesAndOnlySonyText()
    {
        var root = RepositoryRoot();
        var resources = Path.Combine(root, "src", "RetroMediaLab.Emulation.Sony", "Resources");
        var baseEntries = ReadEntries(Path.Combine(resources, "00-Base"));
        var englishEntries = ReadEntries(Path.Combine(resources, "en-US"));
        var expectedModels = new[] { "PocketStation", "PlayStation", "PlayStation2", "Psp", "PsVita", "PlayStation3", "PlayStation4", "PlayStation5" };
        Assert.Contains("Emulation.Family.Sony", baseEntries.Keys);
        Assert.All(expectedModels, model => Assert.Contains(RetroMediaLab.Emulation.Sony.Common.Machines.Common.Constants.MachineConfigurationConstants.ResourceKey(model), baseEntries.Keys));
        Assert.DoesNotContain(englishEntries.Keys, key => key == "Emulation.Family.Sony" || key.StartsWith("Emulation.Sony.Machine.", StringComparison.Ordinal));
        Assert.Contains("Emulation.Error.Pcsx2.HostConfigurationInvalid", englishEntries.Keys);
        Assert.Contains("Emulation.Emulator.pcsx2.Description", englishEntries.Keys);
        Assert.Equal("Sony", baseEntries["Emulation.Family.Sony"]);
        var forbidden = new[] { "Caprice32", "Amstrad", "GenesisPlusGX", "Sega", "Nintendo", "SonyCore" };
        Assert.DoesNotContain(englishEntries.Values, value => forbidden.Any(name => Regex.IsMatch(value, @"\b" + Regex.Escape(name) + @"\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)));
        var files = Directory.EnumerateFiles(Path.Combine(resources, "en-US"), "*.resx").Select(Path.GetFileName).Order(StringComparer.Ordinal).ToArray();
        foreach (var culture in Directory.EnumerateDirectories(resources).Where(path => !Path.GetFileName(path).Equals("00-Base", StringComparison.Ordinal) && !Path.GetFileName(path).Equals("en-US", StringComparison.Ordinal)))
        {
            Assert.False(File.Exists(Path.Combine(culture, "Emulation.resx")));
            Assert.Equal(files, Directory.EnumerateFiles(culture, "*.resx").Select(Path.GetFileName).Order(StringComparer.Ordinal));
            var entries = ReadEntries(culture);
            Assert.Equal(englishEntries.Keys.Order(StringComparer.Ordinal), entries.Keys.Order(StringComparer.Ordinal));
            Assert.DoesNotContain(entries.Values, value => forbidden.Any(name => Regex.IsMatch(value, @"\b" + Regex.Escape(name) + @"\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)));
        }

        static IReadOnlyDictionary<string, string> ReadEntries(string directory)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var path in Directory.EnumerateFiles(directory, "*.resx"))
            {
                var document = new XmlDocument();
                document.Load(path);
                foreach (var element in document.SelectNodes("/root/data")!.Cast<XmlElement>())
                    result.Add(element.GetAttribute("name"), element.SelectSingleNode("value")?.InnerText ?? string.Empty);
            }
            return result;
        }
    }

    [Fact]
    public void MicrosoftCatalogContainsOnlyXboxHardwareWithFixedComponents()
    {
        var models = RetroMediaLab.Emulation.Microsoft.Common.Machines.Common.Dictionaries.ModelCatalog.All;
        Assert.Equal(["Xbox", "Xbox360"], models.Select(model => model.Id));
        var xbox = Assert.Single(models, model => model.Id == "Xbox");
        Assert.Equal(64 * 1024, xbox.RamKib);
        Assert.Equal(["Intel Pentium III Coppermine"], xbox.Processors);
        Assert.Equal("NVIDIA NV2A", xbox.VideoChip);
        Assert.Equal("NVIDIA MCPX / AC'97", xbox.AudioChip);
        Assert.True(xbox.HasBuiltInCompactDiscDrive);
        Assert.True(xbox.SupportsCompactDiscDrive);
        var xbox360 = Assert.Single(models, model => model.Id == "Xbox360");
        Assert.Equal(512 * 1024, xbox360.RamKib);
        Assert.False(xbox360.SupportsCompactDiscDrive);
        Assert.DoesNotContain(models, model => model.BackendModel is "sg1000" or "mastersystem" or "megadrive" or "saturn" or "dreamcast");
    }

    [Fact]
    public void MicrosoftStorageAndSettingsExposeOnlySupportedHardware()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-microsoft-settings-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var module = new MicrosoftEmulationModuleFactory().Create(new EmulationModuleContext(root, root, http));
            foreach (var model in RetroMediaLab.Emulation.Microsoft.Common.Machines.Common.Dictionaries.ModelCatalog.All)
            {
                var configuration = new RetroMediaLab.Emulation.Microsoft.Common.Machines.Common.Contracts.MachineConfiguration(model.Id, "unavailable", Media: []);
                var storage = Assert.IsAssignableFrom<IEmulationStorageSettingsManager>(module).DescribeStorageSettings(configuration);
                if (model.Id == "Xbox")
                {
                    var optical = Assert.Single(storage.AvailableDevices, device => device.Slot == EmulationMediaSlot.Cd0);
                    Assert.Equal([".iso"], optical.AcceptedExtensions);
                }
                else
                    Assert.Empty(storage.AvailableDevices);
                var fields = module.Describe(model.Id, configuration).Blocks.SelectMany(block => block.Fields).ToArray();
                Assert.DoesNotContain(fields, field => field.Id is "configuration.videoResolution" or "configuration.videoMonitor" or "configuration.videoIntensity" or "configuration.videoCrop" or "configuration.floppySound");
                Assert.Equal(EmulationSettingsEditor.Information, fields.Single(field => field.Id == "configuration.ramKib").Editor);
                Assert.Equal($"{model.RamKib} KiB", fields.Single(field => field.Id == "configuration.ramKib").Value);
                Assert.Equal(string.Join(" / ", model.Processors), fields.Single(field => field.Id == "configuration.model.cpu").Value);
                Assert.Equal(model.VideoChip, fields.Single(field => field.Id == "configuration.model.video").Value);
                Assert.Equal(model.AudioChip, fields.Single(field => field.Id == "configuration.model.audio").Value);
            }
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void MicrosoftResourceCatalogUsesCommonCategoriesAndNoUninstalledCoreText()
    {
        var root = RepositoryRoot();
        var resources = Path.Combine(root, "src", "RetroMediaLab.Emulation.Microsoft", "Resources");
        var baseEntries = ReadEntries(Path.Combine(resources, "00-Base"));
        var englishEntries = ReadEntries(Path.Combine(resources, "en-US"));
        Assert.Contains("Emulation.Family.Microsoft", baseEntries.Keys);
        Assert.Contains("Emulation.Microsoft.Machine.Xbox", baseEntries.Keys);
        Assert.Contains("Emulation.Microsoft.Machine.Xbox360", baseEntries.Keys);
        Assert.DoesNotContain(englishEntries.Keys, key => key == "Emulation.Family.Microsoft" || key.StartsWith("Emulation.Microsoft.Machine.", StringComparison.Ordinal));
        Assert.DoesNotContain(englishEntries.Keys, key => key.Contains("MicrosoftCore", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(englishEntries.Values, value => value.Contains("MicrosoftCore", StringComparison.OrdinalIgnoreCase));
        var files = Directory.EnumerateFiles(Path.Combine(resources, "en-US"), "*.resx").Select(Path.GetFileName).Order(StringComparer.Ordinal).ToArray();
        foreach (var culture in Directory.EnumerateDirectories(resources).Where(path => !Path.GetFileName(path).Equals("00-Base", StringComparison.Ordinal) && !Path.GetFileName(path).Equals("en-US", StringComparison.Ordinal)))
        {
            Assert.False(File.Exists(Path.Combine(culture, "Emulation.resx")));
            Assert.Equal(files, Directory.EnumerateFiles(culture, "*.resx").Select(Path.GetFileName).Order(StringComparer.Ordinal));
            var entries = ReadEntries(culture);
            Assert.Equal(englishEntries.Keys.Order(StringComparer.Ordinal), entries.Keys.Order(StringComparer.Ordinal));
            Assert.DoesNotContain(entries.Values, value => value.Contains("MicrosoftCore", StringComparison.OrdinalIgnoreCase));
        }

        static IReadOnlyDictionary<string, string> ReadEntries(string directory)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var path in Directory.EnumerateFiles(directory, "*.resx"))
            {
                var document = new XmlDocument();
                document.Load(path);
                foreach (var element in document.SelectNodes("/root/data")!.Cast<XmlElement>())
                    result.Add(element.GetAttribute("name"), element.SelectSingleNode("value")?.InnerText ?? string.Empty);
            }
            return result;
        }
    }

    [Fact]
    public void NintendoCoreOptionsPreservePersistedValuesAndFillDefaults()
    {
        var input = new RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Contracts.MachineConfiguration(
            "Nes", "mesen", new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["core_option"] = "selected"
            });
        var configured = RetroMediaLab.Emulation.Nintendo.Emulators.Common.Interop.Functions.CoreSettingsFunctions.Configure(input);
        Assert.Equal("selected", configured.Options!["core_option"]);
        foreach (var option in RetroMediaLab.Emulation.Nintendo.Emulators.Mesen.Constants.OptionConstants.All)
            Assert.Equal(option.DefaultValue, configured.Options[option.Key]);
    }

    [Fact]
    public void NintendoBeetleVbSelectsVirtualBoy()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-nintendo-beetlevb-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var context = new EmulationModuleContext(root, root, http);
            var module = new NintendoEmulationModuleFactory().Create(context);
            var configuration = Assert.IsType<RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Contracts.MachineConfiguration>(module.CreateConfiguration("VirtualBoy"));
            Assert.Equal("beetle_vb", configuration.EmulatorId);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void NintendoGameWatchSelectsGameWatchCore()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-nintendo-gamewatch-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var context = new EmulationModuleContext(root, root, http);
            var module = new NintendoEmulationModuleFactory().Create(context);
            var configuration = Assert.IsType<RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Contracts.MachineConfiguration>(module.CreateConfiguration("GameWatch"));
            Assert.Equal("gw", configuration.EmulatorId);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void NintendoCitraSelectsNintendo3Ds()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-nintendo-citra-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var context = new EmulationModuleContext(root, root, http);
            var module = new NintendoEmulationModuleFactory().Create(context);
            var configuration = Assert.IsType<RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Contracts.MachineConfiguration>(module.CreateConfiguration("Nintendo3Ds"));
            Assert.Equal("citra", configuration.EmulatorId);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void NintendoDolphinSelectsGameCubeAndWii()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-nintendo-dolphin-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var context = new EmulationModuleContext(root, root, http);
            var module = new NintendoEmulationModuleFactory().Create(context);
            foreach (var machineId in new[] { "GameCube", "Wii" })
            {
                var configuration = Assert.IsType<RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Contracts.MachineConfiguration>(module.CreateConfiguration(machineId));
                Assert.Equal("dolphin", configuration.EmulatorId);
            }
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void NecBeetlePceFastSelectsPcEngineModels()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-nec-adapter-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var context = new EmulationModuleContext(root, root, http);
            var module = new NecEmulationModuleFactory().Create(context);
            foreach (var machineId in new[] { "PcEngine", "CoreGrafx", "SuperGrafx", "PcEngineDuo", "TurboExpress" })
            {
                var configuration = Assert.IsType<RetroMediaLab.Emulation.Nec.Common.Machines.Common.Contracts.MachineConfiguration>(module.CreateConfiguration(machineId));
                Assert.Equal(machineId == "SuperGrafx" ? "beetle_sgx" : "beetle_pce_fast", configuration.EmulatorId);
            }
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void NintendoSnes9xSelectsSuperNintendo()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-nintendo-snes9x-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var context = new EmulationModuleContext(root, root, http);
            var module = new NintendoEmulationModuleFactory().Create(context);
            var snes = Assert.IsType<RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Contracts.MachineConfiguration>(module.CreateConfiguration("Snes"));
            Assert.Equal("snes9x", snes.EmulatorId);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task SonySwanStationSelectsPlayStation()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sony-swanstation-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var context = new EmulationModuleContext(root, root, http);
            var module = new SonyEmulationModuleFactory().Create(context);
            var initial = module.CreateConfiguration("PlayStation");
            var playStation = Assert.IsType<RetroMediaLab.Emulation.Sony.Common.Machines.Common.Contracts.MachineConfiguration>(await Assert.IsAssignableFrom<IEmulationEmulatorManager>(module).UseEmulatorAsync(initial, "swanstation"));
            Assert.Equal("swanstation", playStation.EmulatorId);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void NintendoGambatteSelectsGameBoyModels()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-nintendo-gambatte-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var context = new EmulationModuleContext(root, root, http);
            var module = new NintendoEmulationModuleFactory().Create(context);
            foreach (var machineId in new[] { "GameBoy", "GameBoyColor" })
            {
                var configuration = Assert.IsType<RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Contracts.MachineConfiguration>(module.CreateConfiguration(machineId));
                Assert.Equal("gambatte", configuration.EmulatorId);
            }
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void NintendoMgbaSelectsGameBoyAdvance()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-nintendo-mgba-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var context = new EmulationModuleContext(root, root, http);
            var module = new NintendoEmulationModuleFactory().Create(context);
            var configuration = Assert.IsType<RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Contracts.MachineConfiguration>(module.CreateConfiguration("GameBoyAdvance"));
            Assert.Equal("mgba", configuration.EmulatorId);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void NintendoMupen64PlusNextSelectsNintendo64()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-nintendo-mupen64-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var context = new EmulationModuleContext(root, root, http);
            var module = new NintendoEmulationModuleFactory().Create(context);
            var configuration = Assert.IsType<RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Contracts.MachineConfiguration>(module.CreateConfiguration("Nintendo64"));
            Assert.Equal("mupen64plus-next", configuration.EmulatorId);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void NintendoMelonDsSelectsNintendoDs()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-nintendo-melonds-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var context = new EmulationModuleContext(root, root, http);
            var module = new NintendoEmulationModuleFactory().Create(context);
            var configuration = Assert.IsType<RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Contracts.MachineConfiguration>(module.CreateConfiguration("NintendoDs"));
            Assert.Equal("melonds", configuration.EmulatorId);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task SonyPcee2SelectsPlayStation2()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sony-pcsx2-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var context = new EmulationModuleContext(root, root, http);
            var module = new SonyEmulationModuleFactory().Create(context);
            var initial = module.CreateConfiguration("PlayStation2");
            var configuration = Assert.IsType<RetroMediaLab.Emulation.Sony.Common.Machines.Common.Contracts.MachineConfiguration>(await Assert.IsAssignableFrom<IEmulationEmulatorManager>(module).UseEmulatorAsync(initial, "pcee2"));
            Assert.Equal("pcee2", configuration.EmulatorId);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void SonyPpssppSelectsPortable()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sony-ppsspp-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var context = new EmulationModuleContext(root, root, http);
            var module = new SonyEmulationModuleFactory().Create(context);
            var configuration = Assert.IsType<RetroMediaLab.Emulation.Sony.Common.Machines.Common.Contracts.MachineConfiguration>(module.CreateConfiguration("Psp"));
            Assert.Equal("ppsspp", configuration.EmulatorId);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task SonyModelsAndStorageMatchPublishedHardware()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sony-settings-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var module = new SonyEmulationModuleFactory().Create(new EmulationModuleContext(root, root, http));
            var expected = new[] { "PocketStation", "PlayStation", "PlayStation2", "Psp", "PsVita", "PlayStation3", "PlayStation4", "PlayStation5" };
            Assert.Equal(expected, SonyModelCatalog.All.Select(model => model.Id));
            Assert.DoesNotContain(SonyModelCatalog.All, model => model.BackendModel is "sg1000" or "mastersystem" or "megadrive" or "saturn" or "dreamcast");
            var supported = SonyModelCatalog.All.Where(model => SonyEmulatorCatalog.All.Any(definition => definition.MachineIds.Contains(model.Id, StringComparer.Ordinal)));
            foreach (var model in supported)
            {
                var configuration = Assert.IsType<RetroMediaLab.Emulation.Sony.Common.Machines.Common.Contracts.MachineConfiguration>(module.CreateConfiguration(model.Id));
                if (model.Id == "PlayStation")
                    configuration = Assert.IsType<RetroMediaLab.Emulation.Sony.Common.Machines.Common.Contracts.MachineConfiguration>(await Assert.IsAssignableFrom<IEmulationEmulatorManager>(module).UseEmulatorAsync(configuration, "swanstation"));
                var storage = Assert.IsAssignableFrom<IEmulationStorageSettingsManager>(module).DescribeStorageSettings(configuration);
                Assert.DoesNotContain(storage.AvailableDevices, device => device.Slot == EmulationMediaSlot.Cartridge0);
                if (model.Id == "PocketStation")
                {
                    Assert.Equal(2, storage.AvailableDevices.Count);
                    var flash = Assert.Single(storage.AvailableDevices, device => device.Slot == EmulationMediaSlot.MemoryCard0);
                    Assert.Equal(EmulationMediaSlot.MemoryCard0, flash.Slot);
                    Assert.True(flash.IsPermanent);
                    Assert.Equal(new[] { ".bin", ".gme", ".mcr", ".mcd", ".mcs", ".pss" }, flash.AcceptedExtensions);
                    Assert.Contains(EmulationMediaSlot.MemoryCard0, storage.ConfiguredSlots);
                    var linkedSlot = new EmulationMediaSlot(EmulationMediaCategory.MemoryCard, 1);
                    var linkedFlash = Assert.Single(storage.AvailableDevices, device => device.Slot == linkedSlot);
                    Assert.False(linkedFlash.IsPermanent);
                    Assert.Equal(flash.AcceptedExtensions, linkedFlash.AcceptedExtensions);
                    Assert.DoesNotContain(linkedSlot, storage.ConfiguredSlots);
                }
                if (model.Id == "PocketStation")
                    Assert.DoesNotContain(storage.AvailableDevices, device => device.Slot == EmulationMediaSlot.Cd0);
                else
                {
                    var optical = Assert.Single(storage.AvailableDevices, device => device.Slot == EmulationMediaSlot.Cd0);
                    Assert.Contains(EmulationMediaSlot.Cd0, storage.ConfiguredSlots);
                    var expectedExtensions = model.Id switch
                    {
                        "Psp" => new[] { ".elf", ".iso", ".cso", ".prx", ".pbp", ".chd" },
                        "PlayStation2" => new[] { ".iso", ".chd", ".cue", ".cso", ".zso", ".gz", ".bin", ".mdf", ".nrg", ".elf", ".irx" },
                        "PlayStation3" => new[] { ".bin", ".self", ".elf", ".pkg", ".iso", ".sfo", ".sfb" },
                        _ => new[] { ".exe", ".psexe", ".cue", ".bin", ".img", ".iso", ".chd", ".pbp", ".ecm", ".mds", ".psf" }
                    };
                    Assert.Equal(expectedExtensions, optical.AcceptedExtensions);
                }

                var fields = module.Describe(model.Id, configuration).Blocks.SelectMany(block => block.Fields).ToArray();
                Assert.DoesNotContain(fields, field => field.Id is "configuration.videoResolution" or "configuration.videoMonitor" or "configuration.videoIntensity" or "configuration.videoCrop" or "configuration.floppySound");
                Assert.Equal(EmulationSettingsEditor.Information, fields.Single(field => field.Id == "configuration.ramKib").Editor);
                Assert.Equal($"{(model.Id == "Psp" ? 65536 : model.RamKib)} KiB", fields.Single(field => field.Id == "configuration.ramKib").Value);
                if (model.Id == "Psp")
                {
                    var psp1000 = module.ApplySettings(configuration, new Dictionary<string, string?> { ["ppsspp_psp_model"] = "psp_1000" });
                    var ram = module.Describe(model.Id, psp1000).Blocks.SelectMany(block => block.Fields).Single(field => field.Id == "configuration.ramKib");
                    Assert.Equal("32768 KiB", ram.Value);
                }
                Assert.Equal(string.Join(" / ", model.Processors), fields.Single(field => field.Id == "configuration.model.cpu").Value);
                Assert.Equal(model.VideoChip, fields.Single(field => field.Id == "configuration.model.video").Value);
                Assert.Equal(model.AudioChip, fields.Single(field => field.Id == "configuration.model.audio").Value);
                Assert.Equal(model.CpuFrequency, fields.Single(field => field.Id == "configuration.model.frequency").Value);
            }
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void NecBeetlePcfxSelectsPcFx()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-nec-beetle-pcfx-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var context = new EmulationModuleContext(root, root, http);
            var module = new NecEmulationModuleFactory().Create(context);
            var configuration = Assert.IsType<RetroMediaLab.Emulation.Nec.Common.Machines.Common.Contracts.MachineConfiguration>(module.CreateConfiguration("PcFx"));
            Assert.Equal("beetle_pcfx_fast", configuration.EmulatorId);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void SegaFlycastSelectsDreamcast()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sega-flycast-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var context = new EmulationModuleContext(root, root, http);
            var module = new SegaEmulationModuleFactory().Create(context);
            var configuration = Assert.IsType<RetroMediaLab.Emulation.Sega.Common.Machines.Common.Contracts.MachineConfiguration>(module.CreateConfiguration("Dreamcast"));
            Assert.Equal("flycast", configuration.EmulatorId);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void SegaFlycastSelectsNaomiModels()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sega-flycast-naomi-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var module = new SegaEmulationModuleFactory().Create(new EmulationModuleContext(root, root, http));
            foreach (var model in new[] { ModelConstants.Naomi, ModelConstants.Naomi2,
                ModelConstants.Atomiswave })
            {
                var configuration = Assert.IsType<MachineConfiguration>(module.CreateConfiguration(model));
                Assert.Equal("flycast", configuration.EmulatorId);
                Assert.Equal(model == ModelConstants.Atomiswave ? ModelConstants.Ram16384Kib : ModelConstants.Ram32768Kib, ModelCatalog.Get(model).RamKib);
            }
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void SegaAdaptersSelectTheMatchingCoreForSaturnAndSc3000()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sega-adapter-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var module = new SegaEmulationModule(root, root, http, Path.Combine(root, "Core"));
            var saturn = Assert.IsType<MachineConfiguration>(module.CreateConfiguration("Saturn"));
            var sc3000 = Assert.IsType<MachineConfiguration>(module.CreateConfiguration("Sc3000"));
            Assert.Equal("yabause", saturn.EmulatorId);
            Assert.Equal("genesisplusgx", sc3000.EmulatorId);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void SegaPicoDrivePublishesItsSupportedMachines()
    {
        var definition = Assert.Single(EmulatorCatalog.All, item => item.Id.Equals("picodrive", StringComparison.Ordinal));
        Assert.Equal([ModelConstants.GameGear, ModelConstants.MasterSystem, ModelConstants.MegaCd, ModelConstants.MegaDrive, ModelConstants.Pico, ModelConstants.Sc3000, ModelConstants.Sg1000, ModelConstants.ThirtyTwoX],
            definition.MachineIds.Order(StringComparer.Ordinal));
        Assert.Contains(ModelCatalog.All, model => model.Id == ModelConstants.ThirtyTwoX);
    }

    [Fact]
    public void SegaMasterSystemExposesItsCartridgeAndSegaCardSlots()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sega-storage-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var module = new SegaEmulationModuleFactory().Create(new EmulationModuleContext(root, root, http));
            var configuration = Assert.IsType<MachineConfiguration>(module.CreateConfiguration("MasterSystem"));
            var storage = Assert.IsAssignableFrom<IEmulationStorageSettingsManager>(module).DescribeStorageSettings(configuration);
            var cartridge = Assert.Single(storage.AvailableDevices, device => device.Slot == EmulationMediaSlot.Cartridge0);
            var segaCard = Assert.Single(storage.AvailableDevices, device => device.Slot == EmulationMediaSlot.Cartridge1);
            Assert.Contains(".sms", cartridge.AcceptedExtensions);
            Assert.Contains(".mv", segaCard.AcceptedExtensions);
            Assert.Equal(EmulationStorageConfigurationKind.CartridgeSlot, segaCard.ConfigurationKind);
            Assert.Equal("Emulation.Sega.MasterSystem.ThreeDGlasses", segaCard.ConfigurationOptionResourceKey);
            Assert.Contains(EmulationMediaSlot.Cartridge0, storage.ConfiguredSlots);
            Assert.Contains(EmulationMediaSlot.Cartridge1, storage.ConfiguredSlots);
            Assert.False(Assert.Single(storage.DeviceSettings!, item => item.Slot == EmulationMediaSlot.Cartridge1).Cartridge!.OptionEnabled);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void SegaMasterSystemKeepsRamInformativeAndMovesThreeDGlassesToSegaCard()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sega-master-system-settings-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var module = new SegaEmulationModuleFactory().Create(new EmulationModuleContext(root, root, http));
            var configuration = Assert.IsType<MachineConfiguration>(module.CreateConfiguration(ModelConstants.MasterSystem));
            var fields = module.Describe(ModelConstants.MasterSystem, configuration).Blocks.SelectMany(block => block.Fields).ToDictionary(field => field.Id, StringComparer.Ordinal);
            Assert.Equal(EmulationSettingsEditor.Information, fields[SettingsConstants.Ram].Editor);
            Assert.Equal(EmulationSettingsEditor.Information, fields[SettingsConstants.VideoChip].Editor);
            Assert.Equal(ModelConstants.VideoSega3155246, fields[SettingsConstants.VideoChip].Value);
            Assert.Equal(EmulationSettingsEditor.Information, fields[SettingsConstants.AudioChip].Editor);
            Assert.Equal(ModelConstants.AudioSn76489, fields[SettingsConstants.AudioChip].Value);
            Assert.DoesNotContain(fields, field => field.Key is "configuration.videoResolution" or "configuration.videoMonitor" or "configuration.videoIntensity" or "configuration.videoCrop" or "configuration.floppySound");
            Assert.DoesNotContain(fields, field => field.Key == SettingsConstants.MasterSystemThreeDGlasses);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void SegaMarkThreeSegaCardDoesNotExposeMasterSystemOnlyOptions()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sega-mark-three-storage-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var module = new SegaEmulationModuleFactory().Create(new EmulationModuleContext(root, root, http));
            var configuration = Assert.IsType<MachineConfiguration>(module.CreateConfiguration(ModelConstants.MarkIII));
            var segaCard = Assert.Single(Assert.IsAssignableFrom<IEmulationStorageSettingsManager>(module).DescribeStorageSettings(configuration).AvailableDevices, device => device.Slot == EmulationMediaSlot.Cartridge1);
            Assert.Equal(EmulationStorageConfigurationKind.None, segaCard.ConfigurationKind);
            Assert.Null(segaCard.ConfigurationOptionResourceKey);
            Assert.Null(segaCard.ConfigurationOptionDetailedResourceKey);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void SegaCardConfigurationPersistsItsGenericOptionAndRemovesCardMediaWhenEnabled()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sega-card-settings-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var cardPath = Path.Combine(root, "game.mv");
        File.WriteAllBytes(cardPath, new byte[0x4000]);
        try
        {
            using var http = new HttpClient();
            var module = new SegaEmulationModuleFactory().Create(new EmulationModuleContext(root, root, http));
            var configuration = Assert.IsType<MachineConfiguration>(module.CreateConfiguration(ModelConstants.MasterSystem)) with
            {
                Media = [new MediaConfiguration(cardPath, MediaCategory.Cartridge, EmulationMediaSlot.Cartridge1, IsInserted: true)]
            };
            var manager = Assert.IsAssignableFrom<IEmulationStorageSettingsManager>(module);
            var described = manager.DescribeStorageSettings(configuration);
            var enabled = described with
            {
                DeviceSettings = [new EmulationStorageDeviceSettings(EmulationMediaSlot.Cartridge1, Cartridge: new CartridgeSlotSettings(true))]
            };
            var applied = Assert.IsType<MachineConfiguration>(manager.ApplyStorageSettings(configuration, enabled));
            Assert.Equal("True", applied.Options![SettingsConstants.MasterSystemThreeDGlasses]);
            Assert.DoesNotContain(applied.Media!, media => media.Slot == EmulationMediaSlot.Cartridge1);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void SegaAtomiswaveExposesFlycastCartridgeStorage()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sega-atomiswave-storage-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var module = new SegaEmulationModuleFactory().Create(new EmulationModuleContext(root, root, http));
            var configuration = Assert.IsType<MachineConfiguration>(module.CreateConfiguration(ModelConstants.Atomiswave));
            var storage = Assert.IsAssignableFrom<IEmulationStorageSettingsManager>(module).DescribeStorageSettings(configuration);
            var cartridge = Assert.Single(storage.AvailableDevices, device => device.Slot == EmulationMediaSlot.Cartridge0);
            Assert.Equal([".lst", ".bin", ".dat", ".zip"], cartridge.AcceptedExtensions);
            Assert.Contains(EmulationMediaSlot.Cartridge0, storage.ConfiguredSlots);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void SegaCatalogListsOfficialPeripheralsIndependentlyOfCoreSupport()
    {
        var model = ModelCatalog.Get("MegaDrive");
        var types = ControllerCatalog.Types(model);
        Assert.Contains(PeripheralCategory.SegaMegaDriveThreeButton, types);
        Assert.Contains(PeripheralCategory.SegaMegaDriveSixButton, types);
        Assert.Contains(PeripheralCategory.SegaMegaMouse, types);
        Assert.Contains(PeripheralCategory.SegaMenacer, types);
        Assert.Contains(PeripheralCategory.SegaActivator, types);
    }

    [Fact]
    public void SegaCatalogIncludesMegaCdAndThirtyTwoXAsSelectableMachines()
    {
        Assert.Contains(ModelCatalog.All, model => model.Id == ModelConstants.MegaCd);
        Assert.Contains(ModelCatalog.All, model => model.Id == ModelConstants.ThirtyTwoX);
        Assert.Contains(ModelCatalog.All, model => model.Id == "MegaDrive");
    }

    [Fact]
    public void SegaMegaDriveStorageExposesEveryPublishedCartridgeExtension()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sega-megadrive-storage-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var module = new SegaEmulationModuleFactory().Create(new EmulationModuleContext(root, root, http));
            var configuration = Assert.IsType<MachineConfiguration>(module.CreateConfiguration(ModelConstants.MegaDrive));
            var storage = Assert.IsAssignableFrom<IEmulationStorageSettingsManager>(module).DescribeStorageSettings(configuration);
            var cartridge = Assert.Single(storage.AvailableDevices, device => device.Slot == EmulationMediaSlot.Cartridge0);
            Assert.Equal(
                [".mdx", ".md", ".smd", ".gen", ".bin", ".bms", ".68k", ".sgd"],
                cartridge.AcceptedExtensions);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void SegaOpticalStorageMatchesTheSelectedMachine()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sega-optical-storage-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var module = new SegaEmulationModuleFactory().Create(new EmulationModuleContext(root, root, http));
            var saturn = Assert.IsType<MachineConfiguration>(module.CreateConfiguration(ModelConstants.Saturn));
            var storageManager = Assert.IsAssignableFrom<IEmulationStorageSettingsManager>(module);
            var saturnDisc = Assert.Single(storageManager.DescribeStorageSettings(saturn).AvailableDevices, device => device.Slot == EmulationMediaSlot.Cd0);
            Assert.Equal([".cue", ".iso", ".mds", ".ccd", ".zip", ".chd", ".m3u"], saturnDisc.AcceptedExtensions);

            var megaDrive = Assert.IsType<MachineConfiguration>(module.CreateConfiguration(ModelConstants.MegaDrive)) with
            {
                Options = new Dictionary<string, string>
                {
                    [SettingsConstants.MegaCdEnabled] = SettingsDescriptionFunctionsConstants.Enabled,
                    [SettingsConstants.MegaCdModel] = ModelConstants.MegaCdI
                }
            };
            var megaCd = Assert.Single(storageManager.DescribeStorageSettings(megaDrive).AvailableDevices, device => device.Slot == EmulationMediaSlot.Cd0);
            Assert.Equal([".m3u", ".cue", ".iso", ".chd"], megaCd.AcceptedExtensions);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void SegaFirmwareSettingsExposeExternalRomPathsForDiscMachines()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sega-firmware-settings-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var module = new SegaEmulationModule(root, root, http, Path.Combine(root, "Core"));
            var saturn = Assert.IsType<MachineConfiguration>(module.CreateConfiguration(ModelConstants.Saturn));
            var dreamcast = Assert.IsType<MachineConfiguration>(module.CreateConfiguration(ModelConstants.Dreamcast));
            var naomi = Assert.IsType<MachineConfiguration>(module.CreateConfiguration(ModelConstants.Naomi));
            var naomi2 = Assert.IsType<MachineConfiguration>(module.CreateConfiguration(ModelConstants.Naomi2));
            var atomiswave = Assert.IsType<MachineConfiguration>(module.CreateConfiguration(ModelConstants.Atomiswave));
            var markIii = Assert.IsType<MachineConfiguration>(module.CreateConfiguration(ModelConstants.MarkIII));
            var masterSystem = Assert.IsType<MachineConfiguration>(module.CreateConfiguration(ModelConstants.MasterSystem));
            var gameGear = Assert.IsType<MachineConfiguration>(module.CreateConfiguration(ModelConstants.GameGear));
            var megaDrive = Assert.IsType<MachineConfiguration>(module.CreateConfiguration(ModelConstants.MegaDrive)) with
            {
                Options = new Dictionary<string, string>
                {
                    [SettingsConstants.MegaCdEnabled] = SettingsDescriptionFunctionsConstants.Enabled
                }
            };

            Assert.Equal(EmulationSettingsEditor.Path, FirmwareField(module, saturn).Editor);
            Assert.Equal(EmulationSettingsEditor.Path, FirmwareField(module, dreamcast).Editor);
            Assert.Equal(EmulationSettingsEditor.Path, FirmwareField(module, naomi).Editor);
            Assert.Equal(EmulationSettingsEditor.Path, FirmwareField(module, naomi2).Editor);
            Assert.Equal(EmulationSettingsEditor.Path, FirmwareField(module, atomiswave).Editor);
            Assert.Equal(EmulationSettingsEditor.Path, FirmwareField(module, markIii).Editor);
            Assert.Equal(EmulationSettingsEditor.Path, FirmwareField(module, masterSystem).Editor);
            Assert.Equal(EmulationSettingsEditor.Path, FirmwareField(module, gameGear).Editor);
            Assert.Equal(EmulationSettingsEditor.Path, FirmwareField(module, megaDrive).Editor);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    private static EmulationSettingsField FirmwareField(SegaEmulationModule module, MachineConfiguration configuration) => module.Describe(configuration.Model, configuration).Blocks.Where(block => block.Tab == EmulationMachineTab.Rom).SelectMany(block => block.Fields).First();
    [Fact]
    public async Task SegaMegaDriveAddonsAreDisabledUntilEnabledAndValidateMedia()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sega-addon-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var thirtyTwoXPath = Path.Combine(root, "game.32x");
        var compactDiscPath = Path.Combine(root, "game.cue");
        File.WriteAllText(thirtyTwoXPath, "placeholder");
        File.WriteAllText(compactDiscPath, "placeholder");
        try
        {
            using var http = new HttpClient();
            var module = new SegaEmulationModuleFactory().Create(new EmulationModuleContext(root, root, http));
            var megaDrive = Assert.IsType<MachineConfiguration>(module.CreateConfiguration(ModelConstants.MegaDrive));
            var disabledStorage = Assert.IsAssignableFrom<IEmulationStorageSettingsManager>(module).DescribeStorageSettings(megaDrive);
            Assert.DoesNotContain(disabledStorage.ConfiguredSlots, slot => slot == EmulationMediaSlot.Cd0);
            var settings = module.Describe(ModelConstants.MegaDrive, megaDrive);
            var fields = settings.Blocks.SelectMany(block => block.Fields).ToDictionary(field => field.Id, StringComparer.Ordinal);
            Assert.Equal("disabled", fields[SettingsConstants.MegaCdEnabled].Value);
            Assert.Equal("disabled", fields[SettingsConstants.MegaDriveThirtyTwoX].Value);

            var invalid = megaDrive with
            {
                Media = [new MediaConfiguration(thirtyTwoXPath, MediaCategory.Cartridge, EmulationMediaSlot.Cartridge0)]
            };
            await Assert.ThrowsAsync<InvalidDataException>(() => module.SaveConfigurationAsync(invalid).AsTask());

            var enabled = megaDrive with
            {
                Options = new Dictionary<string, string>
                {
                    [SettingsConstants.MegaCdEnabled] = SettingsDescriptionFunctionsConstants.Enabled,
                    [SettingsConstants.MegaCdModel] = ModelConstants.MegaCdII,
                    [SettingsConstants.MegaDriveThirtyTwoX] = SettingsDescriptionFunctionsConstants.Enabled
                },
                Media =
                [
                    new MediaConfiguration(thirtyTwoXPath, MediaCategory.Cartridge, EmulationMediaSlot.Cartridge0),
                    new MediaConfiguration(compactDiscPath, MediaCategory.CompactDisc, EmulationMediaSlot.Cd0)
                ]
            };
            var enabledStorage = Assert.IsAssignableFrom<IEmulationStorageSettingsManager>(module).DescribeStorageSettings(enabled);
            Assert.Contains(enabledStorage.AvailableDevices, device => device.Slot == EmulationMediaSlot.Cd0);
            await module.SaveConfigurationAsync(enabled).AsTask();

            var loaded = Assert.Single(await module.LoadConfigurationsAsync());
            var loadedConfiguration = Assert.IsType<MachineConfiguration>(loaded);
            Assert.True(loadedConfiguration.MegaCdEnabled);
            Assert.Equal(ModelConstants.MegaCdII, loadedConfiguration.MegaCdModel);
            Assert.True(loadedConfiguration.ThirtyTwoXEnabled);
            Assert.Contains(loadedConfiguration.Media!, media => media.Slot == EmulationMediaSlot.Cartridge0 && Path.GetExtension(media.Path).Equals(".32x", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(loadedConfiguration.Media!, media => media.Slot == EmulationMediaSlot.Cd0 && Path.GetExtension(media.Path).Equals(".cue", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void GenesisPlusGxFiltersConfigurationOptionsToItsPublishedCatalog()
    {
        var options = new Dictionary<string, string>
        {
            ["genesis_plus_gx_region_detect"] = "pal",
            [SettingsConstants.MegaCdEnabled] = SettingsDescriptionFunctionsConstants.Enabled,
            ["custom"] = "discarded"
        };
        var catalog = new[]
        {
            new CoreOption("genesis_plus_gx_region_detect", "Region", null, null, "ntsc", "ntsc", [new CoreOptionValue("ntsc", "NTSC"), new CoreOptionValue("pal", "PAL")])
        };

        var filtered = FirmwareFunctions.RuntimeOptions(new MachineConfiguration(ModelConstants.MegaDrive, "genesisplusgx", Options: options), string.Empty);

        Assert.Equal("pal", filtered["genesis_plus_gx_region_detect"]);
        Assert.DoesNotContain(SettingsConstants.MegaCdEnabled, filtered.Keys);
        Assert.DoesNotContain("custom", filtered.Keys);
    }

    [Fact]
    public void GenesisPlusGxRejectsAnUnsupportedConfiguredExtension()
    {
        var supported = new HashSet<string>(["md", "m3u"], StringComparer.OrdinalIgnoreCase);

        Assert.Throws<InvalidDataException>(() => ExternalCore.ValidateConfiguredExtensions(supported, ["game.md", "game.32x"]));
    }

    [Fact]
    public void GenesisPlusGxDoesNotBuildAPlaylistForMultipleMedia()
    {
        var media = new[]
        {
            new MediaConfiguration("game.md", MediaCategory.Cartridge, EmulationMediaSlot.Cartridge0),
            new MediaConfiguration("game.cue", MediaCategory.CompactDisc, EmulationMediaSlot.Cd0)
        };

        Assert.Throws<InvalidOperationException>(() => ExternalCore.PrepareContentPath(media));
    }

    [Fact]
    public void SegaOpticalAdaptersOrderMediaWithoutCreatingPlaylists()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sega-media-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var media = new[]
            {
                new MediaConfiguration(Path.Combine(root, "disc-b.cue"), MediaCategory.CompactDisc, EmulationMediaSlot.Cd0, MountOrder: 2),
                new MediaConfiguration(Path.Combine(root, "disc-a.cue"), MediaCategory.CompactDisc, EmulationMediaSlot.Cd0, MountOrder: 1),
                new MediaConfiguration(Path.Combine(root, "ejected.cue"), MediaCategory.CompactDisc, EmulationMediaSlot.Cd0, IsInserted: false, MountOrder: 0)
            };
            var configuration = new MachineConfiguration(ModelConstants.Dreamcast, "flycast", Media: media);
            var flycastOrdered = FlycastExternalCore.ResolveConfiguredMedia(configuration);
            var yabauseOrdered = YabauseExternalCore.ResolveConfiguredMedia(configuration);
            Assert.Equal([media[1], media[0]], flycastOrdered);
            Assert.Equal([media[1], media[0]], yabauseOrdered);
            Assert.Equal(Path.GetFullPath(media[1].Path), FlycastExternalCore.PrepareContentPath(flycastOrdered, root, selectFirst: true));
            Assert.Equal(Path.GetFullPath(media[1].Path), YabauseExternalCore.PrepareContentPath(yabauseOrdered, root, selectFirst: true));


        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void SegaAdaptersOnlyPublishModelsFromTheMachineCatalog()
    {
        var machineIds = ModelCatalog.All.Select(model => model.Id).ToHashSet(StringComparer.Ordinal);
        Assert.All(EmulatorCatalog.All, definition => Assert.All(definition.MachineIds, machineId => Assert.Contains(machineId, machineIds)));
        Assert.All(ModelCatalog.All, model => Assert.NotEmpty(EmulatorCatalog.GetAll(model.Id)));
    }

    [Fact]
    public void SegaInputSettingsNormalizeOfficialControllerVisuals()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sega-input-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var emulation = new SegaEmulationModuleFactory().Create(new EmulationModuleContext(root, root, http));
            var module = Assert.IsAssignableFrom<IEmulationInputSettingsManager>(emulation);
            var megaDrive = Assert.IsType<MachineConfiguration>(emulation.CreateConfiguration("MegaDrive"));
            var configured = megaDrive with
            {
                Input = new InputConfiguration(Controllers: [new ControllerBinding(0, PeripheralCategory.SegaMegaDriveThreeButton, VisualId: EmulationPeripheralHardwareIds.MegaDrive6)])
            };
            var described = module.DescribeInputSettings(configured);
            Assert.Equal(2, described.ControllerPorts.Count);
            var port = described.ControllerPorts[0];
            Assert.Equal(EmulationPeripheralHardwareIds.MegaDrive3, port.VisualId);
            Assert.Contains(port.ControllerChoices, choice => choice.Id == PeripheralCategory.SegaMegaDriveThreeButton.ToString());
            Assert.Contains(port.ControllerChoices, choice => choice.Id == PeripheralCategory.SegaMegaDriveSixButton.ToString());

            var masterSystem = Assert.IsType<MachineConfiguration>(emulation.CreateConfiguration("MasterSystem"));
            var masterPorts = module.DescribeInputSettings(masterSystem).ControllerPorts;
            Assert.Equal(2, masterPorts.Count);
            var masterPort = masterPorts[0];
            Assert.Contains(masterPort.ControllerChoices, choice => choice.Id == PeripheralCategory.SegaLightPhaser.ToString());
            Assert.Equal(EmulationPeripheralHardwareIds.MasterSystem, masterPort.ControllerChoices.Single(choice => choice.Id == PeripheralCategory.SegaMasterSystemController.ToString()).DefaultVisualId);

            var saturn = Assert.IsType<MachineConfiguration>(emulation.CreateConfiguration(ModelConstants.Saturn));
            var saturnPort = module.DescribeInputSettings(saturn).ControllerPorts[0];
            Assert.Equal(EmulationPeripheralHardwareIds.Saturn, saturnPort.VisualId);
            Assert.Equal(EmulationPeripheralHardwareIds.Saturn, saturnPort.ControllerChoices.Single(choice => choice.Id == PeripheralCategory.SegaSaturnController.ToString()).DefaultVisualId);

            var dreamcast = Assert.IsType<MachineConfiguration>(emulation.CreateConfiguration(ModelConstants.Dreamcast));
            var dreamcastPort = module.DescribeInputSettings(dreamcast).ControllerPorts[0];
            Assert.Equal(EmulationPeripheralHardwareIds.Dreamcast, dreamcastPort.VisualId);
            Assert.Equal(EmulationPeripheralHardwareIds.Dreamcast, dreamcastPort.ControllerChoices.Single(choice => choice.Id == PeripheralCategory.SegaDreamcastController.ToString()).DefaultVisualId);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void SegaInputSettingsExposeAResourceForEveryPublishedPeripheral()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sega-input-label-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var module = new SegaEmulationModuleFactory().Create(new EmulationModuleContext(root, root, http));
            var manager = Assert.IsAssignableFrom<IEmulationInputSettingsManager>(module);
            foreach (var model in ModelCatalog.All.Where(item => item.ControllerPortCount > 0))
            {
                var configuration = Assert.IsType<MachineConfiguration>(module.CreateConfiguration(model.Id));
                var settings = manager.DescribeInputSettings(configuration);
                foreach (var choice in settings.ControllerPorts.SelectMany(port => port.ControllerChoices))
                    Assert.False(string.IsNullOrWhiteSpace(choice.DisplayResourceKey));
            }
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task SegaInputSettingsRoundTripPreservesControllerIdentityBindingsAndVisual()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sega-input-roundtrip-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var module = Assert.IsAssignableFrom<IEmulationInputSettingsManager>(new SegaEmulationModuleFactory().Create(new EmulationModuleContext(root, root, http)));
            var emulation = Assert.IsAssignableFrom<IEmulationModule>(module);
            var original = Assert.IsType<MachineConfiguration>(emulation.CreateConfiguration("MegaDrive")) with
            {
                Input = new InputConfiguration(Controllers:
                [
                    new ControllerBinding(0, PeripheralCategory.SegaMegaDriveSixButton,
                        DeviceId: "gameinput:pad-0",
                        Mappings: new Dictionary<string, string>
                        {
                            ["A"] = "Controller:gameinput:pad-0:ButtonA",
                            ["B"] = "Controller:gameinput:pad-0:ButtonB"
                        },
                        VisualId: EmulationPeripheralHardwareIds.MegaDrive6)
                ])
            };

            var described = module.DescribeInputSettings(original);
            var applied = Assert.IsType<MachineConfiguration>(module.ApplyInputSettings(original, described));
            var appliedBinding = Assert.Single(applied.Input!.Controllers!, binding => binding.Port == 0);
            Assert.Equal(PeripheralCategory.SegaMegaDriveSixButton, appliedBinding.Peripheral);
            Assert.Equal("gameinput:pad-0", appliedBinding.DeviceId);
            Assert.Equal(EmulationPeripheralHardwareIds.MegaDrive6, appliedBinding.VisualId);
            Assert.Equal(original.Input!.Controllers![0].Mappings, appliedBinding.Mappings);

            await emulation.SaveConfigurationAsync(applied);
            var loaded = Assert.Single(await emulation.LoadConfigurationsAsync());
            var loadedConfiguration = Assert.IsType<MachineConfiguration>(loaded);
            var loadedBinding = Assert.Single(loadedConfiguration.Input!.Controllers!, binding => binding.Port == 0);
            Assert.Equal(appliedBinding.Peripheral, loadedBinding.Peripheral);
            Assert.Equal(appliedBinding.DeviceId, loadedBinding.DeviceId);
            Assert.Equal(appliedBinding.VisualId, loadedBinding.VisualId);
            Assert.Equal(appliedBinding.Mappings, loadedBinding.Mappings);

            var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
            var restored = JsonSerializer.Deserialize<MachineConfiguration>(JsonSerializer.Serialize(applied, jsonOptions), jsonOptions);
            var restoredBinding = Assert.Single(restored!.Input!.Controllers!, binding => binding.Port == 0);
            Assert.Equal(appliedBinding.Peripheral, restoredBinding.Peripheral);
            Assert.Equal(appliedBinding.DeviceId, restoredBinding.DeviceId);
            Assert.Equal(appliedBinding.VisualId, restoredBinding.VisualId);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void GenesisPlusGxUsesOnlyCorePublishedDevicesAndMapsLightGunPointer()
    {
        var devices = new IReadOnlyList<ControllerDevice>[]
        {
            [new ControllerDevice("Joypad", 1), new ControllerDevice("Mouse", 2)]
        };
        Assert.Equal(1u, ExternalCore.ResolveControllerDevice(devices[0], PeripheralCategory.SegaMegaDriveThreeButton));
        Assert.Equal(2u, ExternalCore.ResolveControllerDevice(devices[0], PeripheralCategory.SegaMegaMouse));
        Assert.Equal(0u, ExternalCore.ResolveControllerDevice(devices[0], PeripheralCategory.SegaLightPhaser));

        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sega-lightgun-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var callbacks = new ExternalHostCallbacks(Path.Combine(root, "system"), Path.Combine(root, "content"), Path.Combine(root, "saves"), new Dictionary<string, string>());
            callbacks.Input = EmulationInputSnapshot.Empty with
            {
                Pointer = EmulationInputSnapshot.Empty.Pointer with
                {
                    DeltaX = 2,
                    DeltaY = -1,
                    Left = true
                }
            };
            callbacks.InputPoll();
            Assert.Equal((short)(ExternalHostCallbacksConstants.PointerCoordinateCenter
                + 2 * ExternalHostCallbacksConstants.PointerCoordinateScale),
                callbacks.ReadInputState(0, ExternalHostCallbacksConstants.LightGunDevice, 0, ExternalHostCallbacksConstants.LightGunScreenX));
            Assert.Equal((short)(ExternalHostCallbacksConstants.PointerCoordinateCenter
                - ExternalHostCallbacksConstants.PointerCoordinateScale),
                callbacks.ReadInputState(0, ExternalHostCallbacksConstants.LightGunDevice, 0, ExternalHostCallbacksConstants.LightGunScreenY));
            Assert.Equal((short)1, callbacks.ReadInputState(0, ExternalHostCallbacksConstants.LightGunDevice, 0, ExternalHostCallbacksConstants.LightGunTrigger));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void SegaFirmwareCatalogIdentifiesOnlyVerifiedSystemProfiles()
    {
        var verified = new[]
        {
            (FirmwareConstants.MegaDriveBiosMd5, ModelConstants.MegaDrive),
            (FirmwareConstants.MegaDriveBiosAlternateMd5, ModelConstants.MegaDrive),
            (FirmwareConstants.MegaCdEuropeBiosMd5, ModelConstants.MegaDrive),
            (FirmwareConstants.MegaCdUnitedStatesBiosMd5, ModelConstants.MegaDrive),
            (FirmwareConstants.MegaCdJapanBiosMd5, ModelConstants.MegaDrive),
            (FirmwareConstants.MasterSystemEuropeBiosMd5, ModelConstants.MasterSystem),
            (FirmwareConstants.MasterSystemEuropeBiosAlternateMd5, ModelConstants.MasterSystem),
            (FirmwareConstants.MasterSystemUnitedStatesBiosAlternateMd5, ModelConstants.MasterSystem),
            (FirmwareConstants.MasterSystemJapanBiosMd5, ModelConstants.MasterSystem),
            (FirmwareConstants.GameGearBiosMd5, ModelConstants.GameGear),
            (FirmwareConstants.SaturnBiosMd5, ModelConstants.Saturn),
            (FirmwareConstants.SaturnBiosEuropeUnitedStatesMd5, ModelConstants.Saturn),
            (FirmwareConstants.SaturnBiosJapanV101Md5, ModelConstants.Saturn),
            (FirmwareConstants.DreamcastBiosMd5, ModelConstants.Dreamcast),
            (FirmwareConstants.NaomiBiosMd5, ModelConstants.Naomi),
            (FirmwareConstants.Naomi2BiosMd5, ModelConstants.Naomi2),
            (FirmwareConstants.AtomiswaveBiosMd5, ModelConstants.Atomiswave)
        };
        foreach (var (md5, model) in verified)
        {
            Assert.True(FirmwareCatalog.TryIdentifyKnown(md5, out var identity));
            Assert.Contains(model, identity.Models);
            Assert.NotEmpty(identity.FileNames);
        }
        Assert.Equal([FirmwareConstants.SaturnBiosFileName], AssertIdentity(FirmwareConstants.SaturnBiosMd5).FileNames);
        Assert.Equal([FirmwareConstants.DreamcastBiosRelativeFileName], AssertIdentity(FirmwareConstants.DreamcastBiosMd5).FileNames);
        Assert.Equal([FirmwareConstants.NaomiBiosRelativeFileName], AssertIdentity(FirmwareConstants.NaomiBiosMd5).FileNames);
        Assert.Equal([FirmwareConstants.Naomi2BiosRelativeFileName], AssertIdentity(FirmwareConstants.Naomi2BiosMd5).FileNames);
        Assert.Equal([FirmwareConstants.AtomiswaveBiosRelativeFileName], AssertIdentity(FirmwareConstants.AtomiswaveBiosMd5).FileNames);
        Assert.Equal([FirmwareConstants.MegaDriveBiosFileName], AssertIdentity(FirmwareConstants.MegaDriveBiosAlternateMd5).FileNames);
        Assert.Equal([FirmwareConstants.MasterSystemEuropeBiosFileName], AssertIdentity(FirmwareConstants.MasterSystemEuropeBiosAlternateMd5).FileNames);
        Assert.Equal([FirmwareConstants.MasterSystemUnitedStatesBiosFileName], AssertIdentity(FirmwareConstants.MasterSystemUnitedStatesBiosAlternateMd5).FileNames);
        Assert.False(FirmwareCatalog.TryIdentifyKnown("00000000000000000000000000000000", out _));

        static (string Name, string Version, string[] Models, string[] FileNames) AssertIdentity(string md5)
        {
            Assert.True(FirmwareCatalog.TryIdentifyKnown(md5, out var identity));
            return identity;
        }
    }

    [Fact]
    public async Task SegaFirmwareScanAllowsUnknownFirmwareWithAnExplicitDestination()
    {
        var root = Path.Combine(Path.GetTempPath(), "retromedialab-sega-firmware-scan-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var http = new HttpClient();
            var sega = Assert.IsType<SegaEmulationModule>(new SegaEmulationModuleFactory().Create(new EmulationModuleContext(root, root, http)));
            var manager = Assert.IsAssignableFrom<IEmulationFirmwareManager>(sega);
            var configuration = Assert.IsType<MachineConfiguration>(sega.CreateConfiguration(ModelConstants.MegaDrive));
            var firmwarePath = Path.Combine(sega.GetFirmwareDirectory(ModelConstants.MegaDrive), "custom-sega-firmware.bin");
            Directory.CreateDirectory(Path.GetDirectoryName(firmwarePath)!);
            await File.WriteAllBytesAsync(firmwarePath, Enumerable.Repeat((byte)0x5a, 4096).ToArray());

            var candidates = await manager.ScanFirmwareAsync(ModelConstants.MegaDrive, configuration);
            Assert.NotEmpty(candidates);
            Assert.All(candidates, candidate =>
            {
                Assert.Equal(firmwarePath, candidate.Path);
                Assert.Equal(EmulationFirmwareCompatibility.Unknown, candidate.Compatibility);
                Assert.NotNull(candidate.DestinationFieldId);
            });
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Theory]
    [InlineData("Nec")]
    [InlineData("Sega")]
    public void FamilyBaseResourcesContainEnglishSourceAndCultureIndependentEntries(string family)
    {
        var root = RepositoryRoot();
        var resources = Path.Combine(root, "src", $"RetroMediaLab.Emulation.{family}", "Resources");
        var baseDirectory = Path.Combine(resources, "00-Base");
        var fallbackDirectory = Path.Combine(resources, "en-US");
        foreach (var fallbackFile in Directory.EnumerateFiles(fallbackDirectory, "*.resx"))
        {
            var baseFile = Path.Combine(baseDirectory, Path.GetFileName(fallbackFile));
            Assert.True(File.Exists(baseFile), baseFile);
            var source = ResxEntries(baseFile);
            foreach (var entry in ResxEntries(fallbackFile))
            {
                Assert.True(source.TryGetValue(entry.Key, out var value), entry.Key);
                Assert.Equal(entry.Value, value);
            }
        }
        var invariantKeys = Directory.EnumerateFiles(baseDirectory, "*.resx").SelectMany(path => ResxEntries(path).Keys)
            .Where(key => key.StartsWith("Emulation.Family.", StringComparison.Ordinal) || key.StartsWith($"Emulation.{family}.Machine.", StringComparison.Ordinal)).ToArray();
        Assert.NotEmpty(invariantKeys);
        foreach (var culture in Directory.EnumerateDirectories(resources).Where(path => Path.GetFileName(path) != "00-Base"))
            foreach (var file in Directory.EnumerateFiles(culture, "*.resx"))
                Assert.DoesNotContain(ResxEntries(file).Keys, key => invariantKeys.Contains(key, StringComparer.Ordinal));

        static IReadOnlyDictionary<string, string> ResxEntries(string path)
        {
            var document = new XmlDocument();
            document.Load(path);
            return document.SelectNodes("/root/data")!.Cast<XmlElement>().ToDictionary(element => element.GetAttribute("name"), element => element.SelectSingleNode("value")!.InnerText, StringComparer.Ordinal);
        }
    }

    [Fact]
    public void SegaChipLabelsArePresentInEveryTranslatedCulture()
    {
        var root = RepositoryRoot();
        var resources = Path.Combine(root, "src", "RetroMediaLab.Emulation.Sega", "Resources");
        Assert.Contains("Emulation.Sega.Video.Chipset", ResxKeys(Path.Combine(resources, "00-Base", "Video.resx")));
        Assert.Contains("Emulation.Sega.Audio.Chip", ResxKeys(Path.Combine(resources, "00-Base", "Machine.resx")));
        Assert.Contains("Emulation.Sega.Video.Chipset", ResxKeys(Path.Combine(resources, "en-US", "Video.resx")));
        Assert.Contains("Emulation.Sega.Audio.Chip", ResxKeys(Path.Combine(resources, "en-US", "Machine.resx")));
        foreach (var culture in Directory.EnumerateDirectories(resources).Where(path => !Path.GetFileName(path).Equals("00-Base", StringComparison.Ordinal) && !Path.GetFileName(path).Equals("en-US", StringComparison.Ordinal)))
        {
            Assert.Contains("Emulation.Sega.Video.Chipset", ResxKeys(Path.Combine(culture, "Video.resx")));
            Assert.Contains("Emulation.Sega.Audio.Chip", ResxKeys(Path.Combine(culture, "Machine.resx")));
        }

        static IReadOnlySet<string> ResxKeys(string path)
        {
            var document = new XmlDocument();
            document.Load(path);
            return document.SelectNodes("/root/data")!.Cast<XmlElement>().Select(element => element.GetAttribute("name")).ToHashSet(StringComparer.Ordinal);
        }
    }

    [Fact]
    public void SegaHelpCataloguesContainOnlyReferencedSettings()
    {
        var root = RepositoryRoot();
        var resources = Path.Combine(root, "src", "RetroMediaLab.Emulation.Sega", "Resources");
        var referenced = new[]
        {
            "General.Model", "General.Emulator", "MasterSystem.Variant",
            "MasterSystem.ThreeDGlasses", "MegaDrive.Model", "MegaDrive.MegaCd",
            "MegaDrive.MegaCd.Enabled", "MegaDrive.32X", "MegaDrive.Region",
            "MegaDrive.VideoStandard", "Cpu.Model", "Cpu.Frequency", "Memory.Ram",
            "Firmware.Integrated", "Audio.Enabled", "Audio.Output"
        }.SelectMany(name => new[]
        {
            "Emulation.Sega.Help." + name + ".Short",
            "Emulation.Sega.Help." + name + ".Detailed"
        }).ToHashSet(StringComparer.Ordinal);
        var obsolete = new[]
        {
            "Emulation.Sega.Help.Video.Resolution.Short",
            "Emulation.Sega.Help.Video.Resolution.Detailed",
            "Emulation.Sega.Help.Video.Monitor.Short",
            "Emulation.Sega.Help.Video.Monitor.Detailed",
            "Emulation.Sega.Help.Video.Intensity.Short",
            "Emulation.Sega.Help.Video.Intensity.Detailed",
            "Emulation.Sega.Help.Video.Crop.Short",
            "Emulation.Sega.Help.Video.Crop.Detailed",
            "Emulation.Sega.Help.Audio.FloppySound.Short",
            "Emulation.Sega.Help.Audio.FloppySound.Detailed"
        };
        foreach (var directory in Directory.EnumerateDirectories(resources).Where(path => !Path.GetFileName(path).Equals("00-Base", StringComparison.Ordinal)))
        {
            var keys = ResxKeys(Path.Combine(directory, "Help.resx")).Union(ResxKeys(Path.Combine(resources, "00-Base", "Help.resx"))).ToHashSet(StringComparer.Ordinal);
            Assert.All(referenced, key => Assert.Contains(key, keys));
            Assert.DoesNotContain(keys, key => obsolete.Contains(key, StringComparer.Ordinal));
        }

        static IReadOnlySet<string> ResxKeys(string path)
        {
            var document = new XmlDocument();
            document.Load(path);
            return document.SelectNodes("/root/data")!.Cast<XmlElement>().Select(element => element.GetAttribute("name")).ToHashSet(StringComparer.Ordinal);
        }
    }

    [Fact]
    public void SecondCartridgeSlotHasAStableHostProtocolValue()
    {
        Assert.Equal(8, EmulationMediaSlot.Cartridge1.ProtocolValue);
        Assert.Equal(EmulationMediaSlot.Cartridge1, EmulationMediaSlot.FromProtocolValue(8));
    }

    private static string RepositoryRoot()
    {
        for (var directory = new DirectoryInfo(Path.GetDirectoryName(typeof(ConsoleFamilyModuleTests).Assembly.Location)!); directory is not null; directory = directory.Parent)
            if (Directory.Exists(Path.Combine(directory.FullName, "src", "RetroMediaLab.Emulation"))) return directory.FullName;
        throw new DirectoryNotFoundException("Repository source directory not found.");
    }

    private static string[] CommonFiles(string root, string family) =>
        Directory.EnumerateFiles(Path.Combine(root, "src", $"RetroMediaLab.Emulation.{family}", "Common"), "*.cs", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(Path.Combine(root, "src", $"RetroMediaLab.Emulation.{family}", "Common"), path))
            .Order(StringComparer.Ordinal)
            .ToArray();
}
