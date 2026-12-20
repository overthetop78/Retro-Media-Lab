using System.Globalization;
using System.IO;
using RetroMediaLab.Emulation.Acorn.Common.Exceptions;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using ModelBPlusConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus.Constants.ModelBPlusConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;

/// <summary>Équipement de série du B+ ; les images ROM restent des fichiers choisis par l'utilisateur.</summary>
internal static class ModelBPlusFunctions
{
    internal static bool IsModel(MachineConfiguration configuration) => configuration.Model is MachineModel.BbcMicroModelBPlus or MachineModel.BbcMicroModelBPlus128;
    internal static int MemoryBytes(MachineConfiguration configuration) => configuration.Options.GetValueOrDefault(SettingsConstants.MainMemory,
        configuration.Model == MachineModel.BbcMicroModelBPlus128 ? ModelBPlusConstants.Memory128 : ModelBPlusConstants.Memory64) switch
    {
        ModelBPlusConstants.Memory64 => ModelBPlusConstants.BaseBytes,
        ModelBPlusConstants.Memory128 => ModelBPlusConstants.ExpandedBytes,
        _ => throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration))
    };
    internal static int Bank(MachineConfiguration configuration, int original) => IsModel(configuration) ? original switch
    {
        Machines.BbcMicro.Common.Constants.DiskConstants.DfsBank => ModelBPlusConstants.DfsBank,
        Machines.BbcMicro.Common.Constants.DiskConstants.NetworkBank => ModelBPlusConstants.NetworkBank,
        _ => original
    } : original;

    internal static string ChipField(int socket) => ModelBPlusConstants.ChipPrefix + ModelBPlusConstants.SocketNames[socket];
    internal static string ChipLabel(int socket) => ModelBPlusConstants.RomGroup + "." + ModelBPlusConstants.SocketNames[socket];
    internal static bool ProvidesBank(MachineConfiguration configuration, int bank) => ModelBPlusConstants.SocketBanks
        .Select((first, socket) => (first, socket)).Any(item => bank >= item.first && bank <= item.first + 1
            && !string.IsNullOrWhiteSpace(configuration.Options.GetValueOrDefault(ChipField(item.socket))));

    internal static IEnumerable<FirmwareSlot> Slots(MachineConfiguration configuration) => Enumerable.Range(0, ModelBPlusConstants.SocketNames.Count)
        .Select(socket => new FirmwareSlot(ChipField(socket), string.Empty, ChipLabel(socket)));

    internal static EmulationSettingsBlock DescribeRoms(MachineConfiguration configuration) => new(ModelBPlusConstants.RomGroup, EmulationMachineTab.Rom, ModelBPlusConstants.RomGroup,
        Enumerable.Range(0, ModelBPlusConstants.SocketNames.Count).Select(socket => new EmulationSettingsField(ChipField(socket), EmulationMachineTab.Rom, ModelBPlusConstants.RomGroup,
            ChipLabel(socket), EmulationSettingsEditor.Path, configuration.Options.GetValueOrDefault(ChipField(socket)),
            DefaultFolderCategory: EmulationDefaultFolderCategory.Firmware, RequiresRestart: true)).ToArray());

    internal static EmulationSettingsBlock DescribeMemory(MachineConfiguration configuration) => new(ModelBPlusConstants.MemoryGroup, EmulationMachineTab.Ram, ModelBPlusConstants.MemoryGroup,
        [new(ModelBPlusConstants.MemoryDescription, EmulationMachineTab.Ram, ModelBPlusConstants.MemoryGroup, ModelBPlusConstants.MemoryDescription, EmulationSettingsEditor.Information,
            string.Create(CultureInfo.InvariantCulture, $"{ModelBPlusConstants.MainBytes / SettingsConstants.Kibibyte} + {ModelBPlusConstants.ShadowBytes / SettingsConstants.Kibibyte} + {ModelBPlusConstants.PrivateBytes / SettingsConstants.Kibibyte} KiB")),
         new(SidewaysExpansionConstants.RamCapacity, EmulationMachineTab.Ram, ModelBPlusConstants.MemoryGroup, SidewaysExpansionConstants.RamCapacity, EmulationSettingsEditor.Information,
            string.Create(CultureInfo.InvariantCulture, $"{(MemoryBytes(configuration) - ModelBPlusConstants.BaseBytes) / SettingsConstants.Kibibyte} KiB"))]);

    internal static IReadOnlyDictionary<int, byte[]> ChipBanks(MachineConfiguration configuration)
    {
        var result = new Dictionary<int, byte[]>();
        for (var socket = 0; socket < ModelBPlusConstants.SocketNames.Count; socket++)
        {
            var path = configuration.Options.GetValueOrDefault(ChipField(socket));
            if (string.IsNullOrWhiteSpace(path)) continue;
            var bytes = File.ReadAllBytes(path);
            if (!AcceptsLength(bytes.Length)) throw new InvalidDataException(ExceptionText.Get(ModelBPlusConstants.RomSizeError));
            var pair = SplitChip(bytes);
            result.Add(ModelBPlusConstants.SocketBanks[socket], pair.First);
            result.Add(ModelBPlusConstants.SocketBanks[socket] + 1, pair.Second);
        }
        return result;
    }

    internal static bool AcceptsLength(long length) => length is ModelBPlusConstants.SmallChipBytes or ModelBPlusConstants.BankBytes or ModelBPlusConstants.ChipBytes;
    internal static (byte[] First, byte[] Second) SplitChip(ReadOnlySpan<byte> bytes)
    {
        if (!AcceptsLength(bytes.Length)) throw new ArgumentException(nameof(bytes));
        var first = new byte[ModelBPlusConstants.BankBytes];
        var second = new byte[ModelBPlusConstants.BankBytes];
        for (var offset = 0; offset < ModelBPlusConstants.BankBytes; offset++)
        {
            first[offset] = bytes[offset % bytes.Length];
            second[offset] = bytes[(offset + ModelBPlusConstants.BankBytes) % bytes.Length];
        }
        return (first, second);
    }
}
