using System.Globalization;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Common.Services;
using ElectronModelConstants = RetroMediaLab.Emulation.Acorn.Common.Machines.AcornElectron.Constants.ElectronModelConstants;
using Tape = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.TapeConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;

internal static partial class ElectronFunctions
{
    internal static bool IsModel(MachineConfiguration configuration) => configuration.Model == MachineModel.AcornElectron;

    internal static IReadOnlyDictionary<string, string> Defaults(MachineConfiguration configuration) =>
        new Dictionary<string, string>(StringComparer.Ordinal) { [Tape.ConnectedOption] = bool.TrueString };

    internal static IAcornMachine Create(MachineConfiguration configuration)
    {
        var system = ReadImage(configuration, EmulatorConstants.SystemFirmware);
        var basic = ReadImage(configuration, EmulatorConstants.BasicFirmware);
        if (basic.Length == 0) basic = system.AsSpan(0, ElectronModelConstants.RomBytes).ToArray();
        else if (basic.Length == ElectronModelConstants.CombinedRomBytes) basic = basic.AsSpan(0, ElectronModelConstants.RomBytes).ToArray();
        if (system.Length == ElectronModelConstants.CombinedRomBytes) system = system.AsSpan(ElectronModelConstants.RomBytes, ElectronModelConstants.RomBytes).ToArray();
        return new ElectronMachine(system, basic);
    }

    internal static IReadOnlyList<EmulationSettingsBlock> Describe(MachineConfiguration configuration) =>
    [
        new(ElectronModelConstants.Group, EmulationMachineTab.Cpu, SettingsConstants.ResourceCpu,
            [new(ElectronModelConstants.Group, EmulationMachineTab.Cpu, ElectronModelConstants.Group, SettingsConstants.ResourceCpu, EmulationSettingsEditor.Selection,
                nameof(HardwareCpu.Mos6502A), [new(nameof(HardwareCpu.Mos6502A), SettingsConstants.CpuResourcePrefix + nameof(HardwareCpu.Mos6502A))], IsEnabled: false)]),
        new(ElectronModelConstants.Group, EmulationMachineTab.Ram, SettingsConstants.ResourceMemory,
            [new(SettingsConstants.MainMemory, EmulationMachineTab.Ram, ElectronModelConstants.Group, SettingsConstants.ResourceMemory,
                EmulationSettingsEditor.Selection, ElectronModelConstants.MemoryKib.ToString(CultureInfo.InvariantCulture),
                [new(ElectronModelConstants.MemoryKib.ToString(CultureInfo.InvariantCulture), string.Empty, ElectronModelConstants.MemoryKib.ToString(CultureInfo.InvariantCulture))], IsEnabled: false)]),
        new(ElectronModelConstants.RomGroup, EmulationMachineTab.Rom, SettingsConstants.ResourceFirmware,
            Slots(configuration).Select(slot => new EmulationSettingsField(slot.FieldId, EmulationMachineTab.Rom, ElectronModelConstants.RomGroup,
                slot.LabelResourceKey, EmulationSettingsEditor.Path, configuration.Options.GetValueOrDefault(slot.FieldId),
                DefaultFolderCategory: EmulationDefaultFolderCategory.Firmware, RequiresRestart: true, RefreshSettingsOnChange: true)).ToArray())
    ];

    internal static IReadOnlyList<InputBindingDefinition> KeyboardDefinitions() => [new(nameof(EmulationKey.Break), ElectronModelConstants.BreakLabel, nameof(EmulationKey.Break))];

    internal static EmulationInputSnapshot MapInput(EmulationInputSnapshot snapshot, MachineConfiguration configuration)
    {
        var bindings = KeyboardDefinitions().ToDictionary(binding => binding.Id, binding => binding.DefaultBinding, StringComparer.Ordinal);
        foreach (var binding in configuration.Input.KeyboardBindings ?? new Dictionary<string, string>()) bindings[binding.Key] = binding.Value;
        return snapshot with { Keys = EmulationSdk.InputProcessing.MapKeyboard(snapshot, bindings), Controllers = [] };
    }

    internal static decimal MemoryKib(MachineConfiguration configuration) => ElectronModelConstants.MemoryKib;

    internal static EmulationConfigurationSummary Summary(MachineConfiguration configuration) => new(
        HardwareModelCatalog.Get(configuration.Model).DisplayNameResourceKey,
        [string.Format(CultureInfo.InvariantCulture, ElectronModelConstants.CpuSummaryFormat, HardwareCpu.Mos6502A),
         string.Format(CultureInfo.InvariantCulture, ElectronModelConstants.MemorySummaryFormat, ElectronModelConstants.MemoryKib),
         string.Format(CultureInfo.InvariantCulture, ElectronModelConstants.CoreSummaryFormat, configuration.Core)]);

    internal static void Validate(MachineConfiguration configuration)
    {
        if (NetworkFunctions.Read(configuration).Enabled || StorageFunctions.HasWinchester(configuration)
            || Enumerable.Range(0, StorageConstants.DriveCount).Any(drive => StorageFunctions.Connected(configuration, drive)))
            throw new ArgumentException(ErrorMessages.IncompatibleMedia, nameof(configuration));
        if (EmulationTapeSettings.Read(configuration.Options).BaudRate is not (0 or ElectronModelConstants.TapeBaud))
            throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration));
    }
}
