using System.IO;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants;
using Settings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants.ComputerTvGameConfigurationConstants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Functions;

internal static class ComputerTvGameConfiguration
{
    internal static IReadOnlyDictionary<string, string> Defaults { get; } = new Dictionary<string, string>();
    internal static IReadOnlyList<FirmwareSlot> FirmwareSlots { get; } = Enumerable.Range(0, Settings.RomFields.Length)
        .Select(index => new FirmwareSlot(Settings.RomFields[index], Settings.RomNames[index],
            Settings.ResourcePrefix + "Rom" + (13 - index), IsRequired: true)).ToArray();

    internal static byte[] LoadProgram(MachineConfiguration configuration)
    {
        var program = new byte[ComputerTvGameBoardConstants.ProgramSize];
        for (var index = 0; index < Settings.RomFields.Length; index++)
        {
            var path = configuration.FirmwarePaths?.GetValueOrDefault(Settings.RomFields[index]);
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException(Message("MissingRom"));
            var image = File.ReadAllBytes(path);
            if (image.Length != 1024) throw new InvalidDataException(Message("InvalidRomSize"));
            image.CopyTo(program, index * 1024);
        }
        return program;
    }

    internal static void Validate(MachineConfiguration configuration)
    {
        if (configuration.Model != Settings.Model || configuration.EmulatorId != RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Constants.NintendoEmuConstants.Id)
            throw new ArgumentException(nameof(configuration));
    }

    internal static EmulationConfigurationSummary Summarize(MachineConfiguration configuration) =>
        new(MachineConfigurationConstants.ResourcePrefix + Settings.Model, []);

    internal static IReadOnlyList<EmulationSettingsBlock> DescribeSettings(MachineConfiguration configuration) =>
    [
        Information(EmulationMachineTab.Cpu, "cpu", SettingsDescriptionFunctionsConstants.ResourceCpuModel, Settings.CpuResource),
        Information(EmulationMachineTab.Ram, "ram", SettingsDescriptionFunctionsConstants.ResourceMemoryMain, Settings.RamResource)
    ];

    private static EmulationSettingsBlock Information(EmulationMachineTab tab, string id, string label, string resource) =>
        new(Settings.Prefix + id, tab, label,
            [new(Settings.Prefix + id, tab, Settings.Prefix + id, label, EmulationSettingsEditor.Information,
                resource, [new(resource, resource)])]);

    private static readonly IEmulationModuleLocalization Localization = CoreHostFunctions.CreateLocalization(
        typeof(ComputerTvGameConfiguration).Assembly, "RetroMediaLab.Emulation.Nintendo.Resources.Emulation");
    private static string Message(string suffix)
    {
        var key = Settings.ResourcePrefix + suffix;
        return Localization.TryGetString(key, System.Globalization.CultureInfo.CurrentUICulture, out var value) ? value : key;
    }
}
