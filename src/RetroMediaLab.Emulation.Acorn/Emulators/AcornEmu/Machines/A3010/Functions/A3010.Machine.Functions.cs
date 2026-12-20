using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Enums;
using System.Globalization;
using System.Security.Cryptography;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Board.Constants;

using A3010ModelConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Constants.A3010ModelConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Functions;

/// <summary>Configuration et assemblage de la machine A3010.</summary>
internal static partial class A3010MachineFunctions
{
    internal static bool IsModel(MachineConfiguration configuration) => IsModel(configuration.Model);
    internal static bool IsModel(MachineModel model) => model == MachineModel.AcornA3010;
    internal static bool IsIntegrated(MachineConfiguration configuration)=>IsIntegrated(configuration.Model);
    internal static bool IsIntegrated(MachineModel model) => true;
    internal static int DefaultMemoryKib(MachineConfiguration configuration) => A3010ModelConstants.DefaultMemoryKib;
    internal static bool HasIde(MachineConfiguration configuration) => false;
    internal static int HardDiskDriveCount(MachineConfiguration configuration)=>IsIntegrated(configuration)?HasIde(configuration)?1:0:HasSt506(configuration)?A3010BoardConstants.HardDiskDrives:0;
    internal static bool IsA3000(MachineConfiguration configuration) => false;
    internal static bool SupportsArthur(MachineConfiguration configuration) => !IsA3000(configuration) && !IsIntegrated(configuration);
    internal static int FloppyDriveCount(MachineConfiguration configuration) =>
        IsA3000(configuration) || IsIntegrated(configuration) ? A3010ModelConstants.A3000FloppyDrives : A3010BoardConstants.FloppyDrives;
    private static IEnumerable<int> MemorySizes(MachineConfiguration configuration) => IsIntegrated(configuration)
        ? A3010ModelConstants.MemorySizesKib.Where(kib=>kib>=DefaultMemoryKib(configuration)&&kib<=A3010ModelConstants.MaximumSingleMemcMemoryKib)
        : A3010ModelConstants.MemorySizesKib.Where(kib => !IsA3000(configuration) || kib >= A3010ModelConstants.DefaultMemoryKib);

    internal static IReadOnlyDictionary<string, string> Defaults(MachineConfiguration configuration) =>
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [SettingsConstants.MainMemory] = DefaultMemoryKib(configuration).ToString(CultureInfo.InvariantCulture),
            [EmulatorConstants.Arm26Execution] = EmulatorConstants.Arm26Interpreter,
            [A3010ModelConstants.CpuOption] = IsIntegrated(configuration)?nameof(HardwareCpu.Arm250):nameof(HardwareCpu.Arm2),
            [A3010ModelConstants.MemcOption] = (IsA3000(configuration) || IsIntegrated(configuration) ? MemcRevision.Memc1A : MemcRevision.Memc1).ToString(),
            [A3010ModelConstants.St506Option] = bool.FalseString,
            [A3010ModelConstants.SerialOption] = (!IsA3000(configuration)).ToString(),
            [EmulatorConstants.VideoOutput] = EmulatorConstants.RgbOutput,
            [StorageConstants.Key(EmulationMediaSlot.Floppy0.Index, StorageConstants.ConnectedOption)] = bool.TrueString
        };

    internal static HardwareCpu Processor(MachineConfiguration configuration) =>
        configuration.Options.GetValueOrDefault(A3010ModelConstants.CpuOption, IsIntegrated(configuration)?nameof(HardwareCpu.Arm250):nameof(HardwareCpu.Arm2)) switch
        {
            nameof(HardwareCpu.Arm2) when !IsIntegrated(configuration) => HardwareCpu.Arm2,
            nameof(HardwareCpu.Arm3) when !IsIntegrated(configuration) => HardwareCpu.Arm3,
            nameof(HardwareCpu.Arm250) when IsIntegrated(configuration) => HardwareCpu.Arm250,
            _ => throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration))
        };

    internal static bool UseDynarec(MachineConfiguration configuration) =>
        configuration.Options.GetValueOrDefault(EmulatorConstants.Arm26Execution, EmulatorConstants.Arm26Interpreter) switch
        {
            EmulatorConstants.Arm26Interpreter => false,
            EmulatorConstants.Arm26Dynarec => true,
            _ => throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration))
        };

    internal static MemcRevision MemoryController(MachineConfiguration configuration) =>
        configuration.Options.GetValueOrDefault(A3010ModelConstants.MemcOption,
            (IsA3000(configuration) || IsIntegrated(configuration) ? MemcRevision.Memc1A : MemcRevision.Memc1).ToString()) switch
        {
            nameof(MemcRevision.Memc1) when !IsA3000(configuration) && !IsIntegrated(configuration) => MemcRevision.Memc1,
            nameof(MemcRevision.Memc1A) => MemcRevision.Memc1A,
            _ => throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration))
        };

    internal static int MemoryBytes(MachineConfiguration configuration)
    {
        if (!int.TryParse(configuration.Options.GetValueOrDefault(SettingsConstants.MainMemory,
                DefaultMemoryKib(configuration).ToString(CultureInfo.InvariantCulture)), NumberStyles.None,
                CultureInfo.InvariantCulture, out var kib) || !MemorySizes(configuration).Contains(kib)
            || kib > A3010ModelConstants.MaximumSingleMemcMemoryKib && MemoryController(configuration) != MemcRevision.Memc1A)
            throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration));
        return kib * A3010ModelConstants.Kibibyte;
    }

    internal static bool HasSt506(MachineConfiguration configuration) =>
        bool.TryParse(configuration.Options.GetValueOrDefault(A3010ModelConstants.St506Option, bool.FalseString), out var enabled)
            && (!enabled || !IsA3000(configuration) && !IsIntegrated(configuration)) ? enabled
            : throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration));

    internal static bool HasSerialPort(MachineConfiguration configuration) =>
        bool.TryParse(configuration.Options.GetValueOrDefault(A3010ModelConstants.SerialOption, (!IsA3000(configuration)).ToString()), out var enabled)
            && (enabled || IsA3000(configuration) && !IsIntegrated(configuration)) ? enabled
            : throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration));

    internal static IAcornMachine Create(MachineConfiguration configuration)
    {
        var rom = ReadSystemRom(configuration, SupportsArthur(configuration));
        AcornFirmware.BySha1.TryGetValue(Convert.ToHexString(SHA1.HashData(rom)), out var identity);
        var profile = identity?.Name.StartsWith(A3010ModelConstants.ArthurNamePrefix, StringComparison.Ordinal) == true
            ? Arm26CmosProfile.Arthur
            : identity?.Version?.StartsWith(A3010ModelConstants.RiscOs3VersionPrefix, StringComparison.Ordinal) == true
                || identity is null && rom.Length == A3010ModelConstants.LargeSystemRomBytes
                ? Arm26CmosProfile.RiscOs3 : Arm26CmosProfile.RiscOs2;
        if (IsIntegrated(configuration)) profile = Arm26CmosProfile.RiscOs3;
        var now = DateTime.Now;
        var cpu = Processor(configuration);
        var floppies = Enumerable.Range(0, FloppyDriveCount(configuration))
            .Where(drive => FloppyConnected(configuration, drive)).Select(drive => drive + 1).DefaultIfEmpty().Max();
        var hardDisks = Enumerable.Range(0, HardDiskDriveCount(configuration))
            .Where(unit => HardDiskConnected(configuration, unit)).Select(unit => unit + 1).DefaultIfEmpty().Max();
        var cmos = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Board.Constants.A3010CmosConstants.Create(profile, now, floppies, hardDisks);
        return new RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3010.Services.A3010Machine(rom, MemoryBytes(configuration), now, cmos) { UseDynarec = UseDynarec(configuration) };
    }

    internal static IReadOnlyList<EmulationSettingsBlock> Describe(MachineConfiguration configuration) =>
    [
        new(A3010ModelConstants.Group, EmulationMachineTab.Cpu, SettingsConstants.ResourceCpu,
            [new(A3010ModelConstants.CpuOption, EmulationMachineTab.Cpu, A3010ModelConstants.Group, SettingsConstants.ResourceCpu,
                EmulationSettingsEditor.Selection, Processor(configuration).ToString(),
                IsIntegrated(configuration)?[new(nameof(HardwareCpu.Arm250),A3010ModelConstants.ResourcePrefix+nameof(HardwareCpu.Arm250))]:[new(nameof(HardwareCpu.Arm2), A3010ModelConstants.ResourcePrefix + nameof(HardwareCpu.Arm2)),
                 new(nameof(HardwareCpu.Arm3), A3010ModelConstants.ResourcePrefix + nameof(HardwareCpu.Arm3))], RequiresRestart: true),
             new(EmulatorConstants.Arm26Execution, EmulationMachineTab.Cpu, A3010ModelConstants.Group, EmulatorConstants.Arm26ExecutionResource,
                EmulationSettingsEditor.Selection,
                UseDynarec(configuration) ? EmulatorConstants.Arm26Dynarec : EmulatorConstants.Arm26Interpreter,
                [new(EmulatorConstants.Arm26Interpreter, EmulatorConstants.Arm26InterpreterResource),
                 new(EmulatorConstants.Arm26Dynarec, EmulatorConstants.Arm26DynarecResource)], RequiresRestart: true)]),
        new(A3010ModelConstants.Group, EmulationMachineTab.Ram, SettingsConstants.ResourceMemory,
            [new(SettingsConstants.MainMemory, EmulationMachineTab.Ram, A3010ModelConstants.Group, SettingsConstants.ResourceMemory,
                EmulationSettingsEditor.Selection, (MemoryBytes(configuration) / A3010ModelConstants.Kibibyte).ToString(CultureInfo.InvariantCulture),
                MemorySizes(configuration).Where(kib => kib <= A3010ModelConstants.MaximumSingleMemcMemoryKib
                    || MemoryController(configuration) == MemcRevision.Memc1A)
                    .Select(kib => new EmulationSettingsChoice(kib.ToString(CultureInfo.InvariantCulture), string.Empty,
                        IsA3000(configuration) && kib == A3010ModelConstants.ExpandedMemoryKib ? A3010ModelConstants.A3000ExpandedMemoryDisplay
                            : string.Format(CultureInfo.InvariantCulture, A3010ModelConstants.MemoryDisplayFormat, kib))).ToArray(), RequiresRestart: true),
             new(A3010ModelConstants.MemcOption, EmulationMachineTab.Ram, A3010ModelConstants.Group, A3010ModelConstants.MemcResource,
                EmulationSettingsEditor.Selection, MemoryController(configuration).ToString(),
                Enum.GetValues<MemcRevision>().Where(revision => !IsA3000(configuration) && !IsIntegrated(configuration)
                    || revision == MemcRevision.Memc1A).Select(revision => new EmulationSettingsChoice(
                    revision.ToString(), A3010ModelConstants.ResourcePrefix + revision)).ToArray(), RequiresRestart: true,
                IsEnabled: !IsA3000(configuration) && !IsIntegrated(configuration), RefreshSettingsOnChange: true)]),
        new(A3010ModelConstants.RomGroup, EmulationMachineTab.Rom, SettingsConstants.ResourceFirmware,
            Slots(configuration).Select(slot => new EmulationSettingsField(slot.FieldId, EmulationMachineTab.Rom,
                A3010ModelConstants.RomGroup, slot.LabelResourceKey, EmulationSettingsEditor.Path,
                configuration.Options.GetValueOrDefault(slot.FieldId), DefaultFolderCategory: EmulationDefaultFolderCategory.Firmware,
                RequiresRestart: true)).ToArray()),
        new(A3010ModelConstants.Group, EmulationMachineTab.Extensions, IsIntegrated(configuration)?A3010ModelConstants.NativeSerialResource:IsA3000(configuration) ? A3010ModelConstants.SerialResource : A3010ModelConstants.St506Resource,
            IsIntegrated(configuration)
            ? [new(A3010ModelConstants.SerialOption,EmulationMachineTab.Extensions,A3010ModelConstants.Group,A3010ModelConstants.NativeSerialResource,EmulationSettingsEditor.Toggle,bool.TrueString,EnabledValue:bool.TrueString,DisabledValue:bool.FalseString,IsEnabled:false)]
            :
            IsA3000(configuration)
            ? [new(A3010ModelConstants.SerialOption, EmulationMachineTab.Extensions, A3010ModelConstants.Group, A3010ModelConstants.SerialResource,
                EmulationSettingsEditor.Toggle, HasSerialPort(configuration).ToString(), EnabledValue: bool.TrueString,
                DisabledValue: bool.FalseString, RequiresRestart: true)]
            : [new(A3010ModelConstants.St506Option, EmulationMachineTab.Extensions, A3010ModelConstants.Group, A3010ModelConstants.St506Resource,
                EmulationSettingsEditor.Toggle, HasSt506(configuration).ToString(), EnabledValue: bool.TrueString,
                DisabledValue: bool.FalseString, RequiresRestart: true, RefreshSettingsOnChange: true)])
    ];

    internal static EmulationConfigurationSummary Summary(MachineConfiguration configuration) => new(
        HardwareModelCatalog.Get(configuration.Model).DisplayNameResourceKey,
        [string.Format(CultureInfo.InvariantCulture, A3010ModelConstants.CpuSummaryFormat, Processor(configuration)),
         string.Format(CultureInfo.InvariantCulture, A3010ModelConstants.MemorySummaryFormat, MemoryBytes(configuration) / A3010ModelConstants.Kibibyte),
         string.Format(CultureInfo.InvariantCulture, A3010ModelConstants.CoreSummaryFormat, configuration.Core)]);

    internal static IReadOnlyList<InputBindingDefinition> KeyboardDefinitions() =>
        [new(nameof(EmulationKey.Break), A3010ModelConstants.BreakResource, nameof(EmulationKey.Break))];

    internal static EmulationInputSnapshot MapInput(EmulationInputSnapshot snapshot, MachineConfiguration configuration)
    {
        var bindings = KeyboardDefinitions().ToDictionary(binding => binding.Id, binding => binding.DefaultBinding, StringComparer.Ordinal);
        foreach (var binding in configuration.Input.KeyboardBindings ?? new Dictionary<string, string>()) bindings[binding.Key] = binding.Value;
        return snapshot with { Keys = EmulationSdk.InputProcessing.MapKeyboard(snapshot, bindings), Controllers = true
            ? InputSnapshotFunctions.Apply(snapshot, configuration.Input).Controllers : [] };
    }

    internal static void Validate(MachineConfiguration configuration)
    {
        _ = Processor(configuration);
        _ = UseDynarec(configuration);
        _ = MemoryController(configuration);
        _ = MemoryBytes(configuration);
        _ = HasSt506(configuration);
        _ = HasSerialPort(configuration);
        if (NetworkFunctions.Read(configuration).Enabled) throw new ArgumentException(ErrorMessages.IncompatibleMedia, nameof(configuration));
        ValidateStorage(configuration);
    }
}
