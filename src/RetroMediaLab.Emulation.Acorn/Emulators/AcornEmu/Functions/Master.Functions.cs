using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master512.Coprocessor.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Turbo.Coprocessor.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Tube.Enums;
using System.Globalization;
using RetroMediaLab.Emulation.Acorn.Common.Constants;
using System.IO;
using RetroMediaLab.Emulation.Acorn.Common.Exceptions;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Functions;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master128;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Turbo;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Master512;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Et;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Compact;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using MasterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants.MasterConstants;
using MasterSettingsConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants.MasterSettingsConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;

internal static class MasterFunctions
{
    internal static bool IsModel(MachineConfiguration configuration) => IsModel(configuration.Model);
    internal static bool IsModel(MachineModel model) => model is MachineModel.BbcMaster128 or MachineModel.BbcMasterET or MachineModel.BbcMasterCompact;
    internal static bool IsEt(MachineConfiguration configuration) => configuration.Model == MachineModel.BbcMasterET;
    internal static bool IsCompact(MachineConfiguration configuration) => configuration.Model == MachineModel.BbcMasterCompact;
    internal static string ChipField(int bank) => MasterSettingsConstants.ChipPrefix + bank.ToString(CultureInfo.InvariantCulture);
    internal static MasterCoprocessor Coprocessor(MachineConfiguration configuration)
    {
        var value = configuration.Options.GetValueOrDefault(MasterSettingsConstants.Coprocessor, nameof(MasterCoprocessor.None));
        if (!Enum.TryParse<MasterCoprocessor>(value, out var result) || !Enum.IsDefined(result)
            || configuration.Model != MachineModel.BbcMaster128 && result != MasterCoprocessor.None) throw new ArgumentException(nameof(configuration));
        return result;
    }
    internal static HardwareCpu? CoprocessorCpu(MachineConfiguration configuration) => Coprocessor(configuration) switch
    {
        MasterCoprocessor.Turbo => HardwareCpu.Gte65C102, MasterCoprocessor.Master512 => HardwareCpu.Intel80186, _ => null
    };
    internal static decimal MemoryKib(MachineConfiguration configuration) => MasterSettingsConstants.MemoryKib + (Coprocessor(configuration) switch
    {
        MasterCoprocessor.Turbo => MasterSettingsConstants.TurboMemoryKib, MasterCoprocessor.Master512 => MasterSettingsConstants.Master512MemoryKib, _ => 0
    });
    private static byte[] CoprocessorRom(MachineConfiguration configuration)
    {
        if (Coprocessor(configuration) == MasterCoprocessor.None) return [];
        var path = configuration.Options.GetValueOrDefault(MasterSettingsConstants.CoprocessorRom);
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) throw new EmulationException(ErrorCategory.Firmware, ErrorCode.FirmwareMissing,
            ExceptionText.Get(CoreErrorResourceKeys.NamedFirmwareMissing, ExceptionText.Get(MasterSettingsConstants.CoprocessorRomLabel)), isLocalized: true);
        var bytes = File.ReadAllBytes(path);
        var expected = Coprocessor(configuration) == MasterCoprocessor.Turbo ? TurboBoardConstants.RomBytes : Master512BoardConstants.RomBytes;
        if (bytes.Length != expected)
            throw new EmulationException(ErrorCategory.Firmware, ErrorCode.FirmwareInvalid, ExceptionText.Get(CoreErrorResourceKeys.FirmwareInvalid), isLocalized: true);
        return bytes;
    }
    internal static bool HasFixedDrive(MachineConfiguration configuration) => IsCompact(configuration);
    internal static IReadOnlyDictionary<string, string> Defaults(MachineConfiguration configuration) => new Dictionary<string, string>
    {
        [SettingsConstants.MainMemory] = MasterSettingsConstants.Memory128,
        [StorageConstants.ControllerOption] = StorageConstants.AcornWd1770,
        [StorageConstants.Key(0, StorageConstants.ConnectedOption)] = HasFixedDrive(configuration).ToString(),
        [NetworkConstants.Enabled] = IsEt(configuration).ToString()
    };
    private static bool HasSystemBundle(MachineConfiguration configuration)
    {
        var path = configuration.Options.GetValueOrDefault(EmulatorConstants.SystemFirmware);
        return !string.IsNullOrWhiteSpace(path) && File.Exists(path) && new FileInfo(path).Length == MasterConstants.SystemBytes;
    }
    internal static byte[] SystemImage(MachineConfiguration configuration)
    {
        var path = configuration.Options.GetValueOrDefault(EmulatorConstants.SystemFirmware);
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            throw new EmulationException(ErrorCategory.Firmware, ErrorCode.FirmwareMissing, ExceptionText.Get(CoreErrorResourceKeys.NamedFirmwareMissing, FirmwareRomNames.Mos), isLocalized: true);
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length != MasterConstants.BankBytes && bytes.Length != (configuration.Model == MachineModel.BbcMaster128 ? MasterConstants.SystemBytes : MasterConstants.CompactSystemBytes))
            throw new EmulationException(ErrorCategory.Firmware, ErrorCode.FirmwareInvalid, ExceptionText.Get(MasterSettingsConstants.FirmwareSizeError), isLocalized: true);
        return bytes;
    }
    internal static IAcornMachine Create(MachineConfiguration configuration)
    {
        var system = SystemImage(configuration);
        var banks = new Dictionary<int, byte[]>();
        if (system.Length == MasterConstants.SystemBytes)
            for (var bank = MasterConstants.FirstSystemBank; bank <= 15; bank++) banks[bank] = system.AsSpan((bank - MasterConstants.FirstSystemBank + 1) * MasterConstants.BankBytes, MasterConstants.BankBytes).ToArray();
        else if (system.Length == MasterConstants.CompactSystemBytes)
            for (var offset = 1; offset < 4; offset++) banks[MasterConstants.CompactBasicBank + offset - 2] = system.AsSpan(offset * MasterConstants.BankBytes, MasterConstants.BankBytes).ToArray();
        foreach (var bank in MasterSettingsConstants.ExtensionBanks.Concat(MasterSettingsConstants.InternalBanks))
        {
            var path = configuration.Options.GetValueOrDefault(ChipField(bank));
            if (!string.IsNullOrWhiteSpace(path)) banks[bank] = BbcMicroFirmwareFunctions.GetRomBytes(File.ReadAllBytes(path), FirmwareCategory.Language);
        }
        var basicBank = IsCompact(configuration) ? MasterConstants.CompactBasicBank : MasterConstants.BasicBank;
        if (!banks.TryGetValue(basicBank, out var basic)) basic = FirmwareFunctions.Read(configuration, EmulatorConstants.BasicFirmware);
        banks.Remove(basicBank);
        foreach (var bank in RequiredInternalBanks(configuration))
            if (!banks.ContainsKey(bank)) throw new EmulationException(ErrorCategory.Firmware, ErrorCode.FirmwareMissing,
                ExceptionText.Get(CoreErrorResourceKeys.NamedFirmwareMissing, ExceptionText.Get(BankLabel(configuration, bank))), isLocalized: true);
        var network = NetworkFunctions.Read(configuration);
        if (network.Enabled && !banks.ContainsKey(8)) banks[8] = FirmwareFunctions.Read(configuration, NetworkConstants.Firmware);
        var characters = FirmwareFunctions.Read(configuration, EmulatorConstants.CharacterFirmware);
        bool winchester = !IsEt(configuration) && !IsCompact(configuration) && StorageFunctions.HasWinchester(configuration);
        var standard = VideoStandardFunctions.Resolve(configuration);
        var coprocessor = Coprocessor(configuration);
        var coprocessorRom = CoprocessorRom(configuration);
        bool pointer = PointerInputFunctions.Connected(configuration);
        if (IsEt(configuration))
            return new BbcMasterEtBoard(system.AsSpan(0, MasterConstants.BankBytes), basic, MasterConstants.MainBytes,
                characters, diskInterface: false, optionRoms: banks,
                wd1770: true, winchesterInterface: false,
                econetInterface: network.Enabled, econetStation: network.Station, econetCyclesPerByte: network.CyclesPerByte,
                expandedIo: false, videoStandard: standard, userPortPointer: pointer);
        if (IsCompact(configuration))
            return new BbcMasterCompactBoard(system.AsSpan(0, MasterConstants.BankBytes), basic, MasterConstants.MainBytes,
                characters, diskInterface: true, optionRoms: banks,
                wd1770: true, winchesterInterface: false,
                econetInterface: network.Enabled, econetStation: network.Station, econetCyclesPerByte: network.CyclesPerByte,
                expandedIo: true, videoStandard: standard, userPortPointer: pointer);
        if (coprocessor == MasterCoprocessor.Turbo)
            return new BbcMasterTurboBoard(system.AsSpan(0, MasterConstants.BankBytes), basic, MasterConstants.MainBytes,
                characters, diskInterface: true, optionRoms: banks,
                wd1770: true, winchesterInterface: winchester,
                econetInterface: network.Enabled, econetStation: network.Station, econetCyclesPerByte: network.CyclesPerByte,
                expandedIo: true, videoStandard: standard, coprocessorRom: coprocessorRom, userPortPointer: pointer);
        if (coprocessor == MasterCoprocessor.Master512)
            return new BbcMaster512Board(system.AsSpan(0, MasterConstants.BankBytes), basic, MasterConstants.MainBytes,
                characters, diskInterface: true, optionRoms: banks,
                wd1770: true, winchesterInterface: winchester,
                econetInterface: network.Enabled, econetStation: network.Station, econetCyclesPerByte: network.CyclesPerByte,
                expandedIo: true, videoStandard: standard, coprocessorRom: coprocessorRom, userPortPointer: pointer);
        return new BbcMaster128Board(system.AsSpan(0, MasterConstants.BankBytes), basic, MasterConstants.MainBytes,
            characters, diskInterface: true, optionRoms: banks,
            wd1770: true, winchesterInterface: winchester,
            econetInterface: network.Enabled, econetStation: network.Station, econetCyclesPerByte: network.CyclesPerByte,
            expandedIo: true, videoStandard: standard, userPortPointer: pointer);
    }
    private static string BankLabel(MachineConfiguration configuration, int bank) => (IsCompact(configuration) && MasterSettingsConstants.InternalBanks.Contains(bank) ? MasterSettingsConstants.CompactBankPrefix : MasterSettingsConstants.RomGroup) + bank.ToString(CultureInfo.InvariantCulture);
    private static IEnumerable<int> RequiredInternalBanks(MachineConfiguration configuration) => IsEt(configuration) ? [MasterSettingsConstants.TerminalBank]
        : IsCompact(configuration) ? [MasterSettingsConstants.AdfsBank, MasterSettingsConstants.TerminalBank] : [];
    private static IEnumerable<int> VisibleInternalBanks(MachineConfiguration configuration) => HasSystemBundle(configuration) ? []
        : MasterSettingsConstants.InternalBanks.Where(bank => bank != (IsCompact(configuration) ? MasterConstants.CompactBasicBank : MasterConstants.BasicBank));
    internal static IEnumerable<FirmwareSlot> Slots(MachineConfiguration configuration)
    {
        yield return new(EmulatorConstants.SystemFirmware, string.Empty, EmulatorConstants.SystemFirmwareLabel, IsRequired: true);
        if (!HasSystemBundle(configuration)) yield return new(EmulatorConstants.BasicFirmware, string.Empty, MasterSettingsConstants.BasicLabel, IsRequired: true);
        if (Coprocessor(configuration) != MasterCoprocessor.None) yield return new(MasterSettingsConstants.CoprocessorRom, string.Empty, MasterSettingsConstants.CoprocessorRomLabel, IsRequired: true);
        yield return new(EmulatorConstants.CharacterFirmware, string.Empty, MasterSettingsConstants.CharacterLabel, IsRequired: true);
        if (NetworkFunctions.Read(configuration).Enabled) yield return new(NetworkConstants.Firmware, string.Empty, MasterSettingsConstants.NetworkRomLabel, IsRequired: string.IsNullOrWhiteSpace(configuration.Options.GetValueOrDefault(ChipField(MasterSettingsConstants.NetworkBank))));
        foreach (var bank in MasterSettingsConstants.ExtensionBanks.Concat(VisibleInternalBanks(configuration))) yield return new(ChipField(bank), string.Empty, BankLabel(configuration, bank), IsRequired: RequiredInternalBanks(configuration).Contains(bank), DisplayName: ExceptionText.Get(BankLabel(configuration, bank)));
    }
    private static EmulationSettingsBlock Video(MachineConfiguration configuration) => new(VideoStandardConstants.Option, EmulationMachineTab.Video, VideoStandardConstants.Label,
        [new(VideoStandardConstants.Option, EmulationMachineTab.Video, VideoStandardConstants.Option, VideoStandardConstants.Label, EmulationSettingsEditor.Selection,
            configuration.Options.GetValueOrDefault(VideoStandardConstants.Option, VideoStandardConstants.Automatic),
            [new(VideoStandardConstants.Automatic, VideoStandardConstants.AutomaticLabel), new(VideoStandardConstants.Pal, VideoStandardConstants.PalLabel), new(VideoStandardConstants.Ntsc, VideoStandardConstants.NtscLabel)], RequiresRestart: true)]);
    internal static IReadOnlyList<EmulationSettingsBlock> Describe(MachineConfiguration configuration)
    {
        var main = Slots(configuration).Where(slot => slot.FieldId != MasterSettingsConstants.CoprocessorRom && slot.FieldId != NetworkConstants.Firmware && !MasterSettingsConstants.ExtensionBanks.Any(bank => slot.FieldId == ChipField(bank))).Select(slot =>
            new EmulationSettingsField(slot.FieldId, EmulationMachineTab.Rom, MasterSettingsConstants.FirmwareBlock, slot.LabelResourceKey, EmulationSettingsEditor.Path,
                configuration.Options.GetValueOrDefault(slot.FieldId), DefaultFolderCategory: EmulationDefaultFolderCategory.Firmware, RequiresRestart: true, RefreshSettingsOnChange: slot.FieldId == EmulatorConstants.SystemFirmware)).ToArray();
        var chips = MasterSettingsConstants.ExtensionBanks.Select(bank => new EmulationSettingsField(ChipField(bank), EmulationMachineTab.Rom, MasterSettingsConstants.RomGroup,
            BankLabel(configuration, bank), EmulationSettingsEditor.Path, configuration.Options.GetValueOrDefault(ChipField(bank)), DefaultFolderCategory: EmulationDefaultFolderCategory.Firmware, RequiresRestart: true)).ToArray();
        var coprocessor = new EmulationSettingsBlock(MasterSettingsConstants.CoprocessorGroup, EmulationMachineTab.Extensions, MasterSettingsConstants.CoprocessorGroup,
            [new(MasterSettingsConstants.Coprocessor, EmulationMachineTab.Extensions, MasterSettingsConstants.CoprocessorGroup, MasterSettingsConstants.CoprocessorGroup, EmulationSettingsEditor.Selection,
                Coprocessor(configuration).ToString(),
                [new(nameof(MasterCoprocessor.None), MemoryExtensionConstants.NoneLabel),
                 new(nameof(MasterCoprocessor.Turbo), MasterSettingsConstants.TurboLabel), new(nameof(MasterCoprocessor.Master512), MasterSettingsConstants.Master512Label)],
                RequiresRestart: true, RefreshSettingsOnChange: true),
             new(MasterSettingsConstants.CoprocessorRom, EmulationMachineTab.Extensions, MasterSettingsConstants.CoprocessorGroup, MasterSettingsConstants.CoprocessorRomLabel,
                 EmulationSettingsEditor.Path, configuration.Options.GetValueOrDefault(MasterSettingsConstants.CoprocessorRom),
                 IsVisible: Coprocessor(configuration) != MasterCoprocessor.None,
                 DefaultFolderCategory: EmulationDefaultFolderCategory.Firmware, RequiresRestart: true)],
            IsVisible: configuration.Model == MachineModel.BbcMaster128);
        return [coprocessor, new(MasterSettingsConstants.FirmwareBlock, EmulationMachineTab.Rom, MasterSettingsConstants.FirmwareLabel, main),
            new(MasterSettingsConstants.RomGroup, EmulationMachineTab.Rom, MasterSettingsConstants.RomGroup, chips),
            new(MasterSettingsConstants.MemoryGroup, EmulationMachineTab.Ram, MasterSettingsConstants.MemoryGroup,
                [new(MasterSettingsConstants.MemoryDescription, EmulationMachineTab.Ram, MasterSettingsConstants.MemoryGroup, MasterSettingsConstants.MemoryDescription, EmulationSettingsEditor.Information, MasterSettingsConstants.Memory128Display)]),
            .. NetworkFunctions.Describe(configuration), Video(configuration)];
    }
}
