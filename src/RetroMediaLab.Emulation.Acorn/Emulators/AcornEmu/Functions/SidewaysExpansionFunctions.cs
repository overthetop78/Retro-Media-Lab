using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Functions;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Constants;
using RetroMediaLab.Emulation.Acorn.Common.Exceptions;
using System.Globalization;
using System.IO;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using EmulatorConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.EmulatorConstants;
using StorageConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.StorageConstants;
using FloppyExtensionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.FloppyExtensionConstants;
using NetworkConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.NetworkConstants;
using SidewaysExpansionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.SidewaysExpansionConstants;
using DiskConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.DiskConstants;
using MemoryExtensionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.MemoryExtensionConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;

/// <summary>Configuration et images des puces réelles, sans interpréter une grosse puce comme une ROM 16 Kio.</summary>
internal static class SidewaysExpansionFunctions
{
    /// <summary>Décode exclusivement les montages de un à quatre modules réellement décrits.</summary>
    internal static SidewaysExpansionSettings Read(MachineConfiguration configuration)
    {
        var value = configuration.Options.GetValueOrDefault(SidewaysExpansionConstants.Option, SidewaysExpansionConstants.None);
        if (value == SidewaysExpansionConstants.None) return new();
        if (SidewaysExpansionConstants.AriesModels.TryGetValue(value, out var ariesRam))
        {
            if (BbcMicroMemoryFunctions.MainBytes(configuration) != BbcMicroModelConstants.ThirtyTwoKibibytes) throw new ArgumentException(ExceptionText.Get(MemoryExtensionConstants.RequiresMainRam), nameof(configuration));
            return new(AriesB12: true, AriesRamBytes: ariesRam);
        }
        foreach (var ramRom in new[] { true, false })
        {
            var prefix = ramRom ? SidewaysExpansionConstants.RamRomPrefix : SidewaysExpansionConstants.EpromPrefix;
            if (value.StartsWith(prefix, StringComparison.Ordinal) && int.TryParse(value.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var count) && count is >= 1 and <= SidewaysExpansionConstants.SocketCount && value == prefix + count.ToString(CultureInfo.InvariantCulture))
                return new(count, ramRom);
        }
        throw new ArgumentException(nameof(configuration));
    }

    /// <summary>Identifiant persistant d'une puce de support physique.</summary>
    internal static string ChipField(int socket) => SidewaysExpansionConstants.ChipPrefix + socket.ToString(CultureInfo.InvariantCulture);

    private static string ChipField(SidewaysExpansionSettings settings, int socket) =>
        (settings.AriesB12 ? SidewaysExpansionConstants.AriesChipPrefix : SidewaysExpansionConstants.ChipPrefix) + socket.ToString(CultureInfo.InvariantCulture);

    private static string ChipLabel(SidewaysExpansionSettings settings, int socket) =>
        settings.AriesB12 ? SidewaysExpansionConstants.AriesSocketLabels[socket] : SidewaysExpansionConstants.SocketLabels[socket];

    /// <summary>Banque physique d'un rôle installé avant l'extension.</summary>
    internal static int NativeBank(MachineConfiguration configuration, int bank) => ModelBPlusFunctions.Bank(configuration, Read(configuration).MapNativeBank(bank));

    /// <summary>Choix du matériel installé, indépendant de l'affichage de sa capacité RAM.</summary>
    internal static EmulationSettingsBlock Describe(MachineConfiguration configuration)
    {
        _ = Read(configuration);
        var choices = new List<EmulationSettingsChoice> { new(SidewaysExpansionConstants.None, MemoryExtensionConstants.NoneLabel, NumericValue: 0) };
        foreach (var ramRom in new[] { true, false })
            for (var count = 1; count <= SidewaysExpansionConstants.SocketCount; count++)
                choices.Add(new((ramRom ? SidewaysExpansionConstants.RamRomPrefix : SidewaysExpansionConstants.EpromPrefix) + count.ToString(CultureInfo.InvariantCulture), string.Empty,
                    string.Format(CultureInfo.InvariantCulture, SidewaysExpansionConstants.AssemblyDisplayFormat, ramRom ? SidewaysExpansionConstants.RamRomName : SidewaysExpansionConstants.EpromName, count), ramRom ? count * SidewaysExpansionConstants.RamBytesPerModule : 0));
        if (BbcMicroMemoryFunctions.MainBytes(configuration) == BbcMicroModelConstants.ThirtyTwoKibibytes)
            foreach (var model in SidewaysExpansionConstants.AriesModels)
                choices.Add(new(model.Key, string.Empty, string.Format(CultureInfo.InvariantCulture, SidewaysExpansionConstants.AriesDisplayFormat, model.Value / SettingsConstants.Kibibyte), model.Value));
        return new(SidewaysExpansionConstants.ExtensionGroup, EmulationMachineTab.Extensions, SidewaysExpansionConstants.ExtensionGroup,
            [new(SidewaysExpansionConstants.Option, EmulationMachineTab.Extensions, SidewaysExpansionConstants.ExtensionGroup, SidewaysExpansionConstants.CardLabel, EmulationSettingsEditor.Selection, configuration.Options.GetValueOrDefault(SidewaysExpansionConstants.Option, SidewaysExpansionConstants.None), choices, ExplanationResourceKey: SidewaysExpansionConstants.Help, RequiresRestart: true, RefreshSettingsOnChange: true),
             .. DescribeRoms(configuration).Fields.Where(_ => !ModelBPlusFunctions.IsModel(configuration))
                 .Select(field => field with { Tab = EmulationMachineTab.Extensions, BlockId = SidewaysExpansionConstants.ExtensionGroup })]);
    }

    /// <summary>La RAM physique ajoutée est comptée une seule fois, dans l'onglet RAM.</summary>
    internal static EmulationSettingsBlock DescribeRam(MachineConfiguration configuration)
    {
        var settings = Read(configuration);
        return new(SidewaysExpansionConstants.Group, EmulationMachineTab.Ram, SidewaysExpansionConstants.Group,
            [new(SidewaysExpansionConstants.RamCapacity, EmulationMachineTab.Ram, SidewaysExpansionConstants.Group, SidewaysExpansionConstants.RamCapacity, EmulationSettingsEditor.Information,
                string.Create(CultureInfo.InvariantCulture, $"{settings.RamBytes / SettingsConstants.Kibibyte} KiB"), NumericValue: settings.RamBytes)],
            IsVisible: settings.Modules > 0 || settings.AriesB12);
    }

    /// <summary>Un chemin par puce, uniquement pour les supports utilisés ; les chemins retirés restent enregistrés.</summary>
    internal static EmulationSettingsBlock DescribeRoms(MachineConfiguration configuration)
    {
        if (ModelBPlusFunctions.IsModel(configuration)) return ModelBPlusFunctions.DescribeRoms(configuration);
        var settings = Read(configuration);
        return new(SidewaysExpansionConstants.RomGroup, EmulationMachineTab.Rom, SidewaysExpansionConstants.RomGroup,
            Enumerable.Range(0, settings.RomSocketCount).Select(socket => new EmulationSettingsField(ChipField(settings, socket), EmulationMachineTab.Rom, SidewaysExpansionConstants.RomGroup,
                ChipLabel(settings, socket), EmulationSettingsEditor.Path, configuration.Options.GetValueOrDefault(ChipField(settings, socket)), DefaultFolderCategory: EmulationDefaultFolderCategory.Firmware, RequiresRestart: true)).ToArray(), IsVisible: settings.RomSocketCount > 0);
    }

    /// <summary>Annonce les fichiers de puce au sélecteur ROM commun.</summary>
    internal static IEnumerable<FirmwareSlot> Slots(MachineConfiguration configuration)
    {
        var settings = Read(configuration);
        if (ModelBPlusFunctions.IsModel(configuration)) return ModelBPlusFunctions.Slots(configuration);
        return Enumerable.Range(0, settings.RomSocketCount).Select(socket => new FirmwareSlot(ChipField(settings, socket), string.Empty, ChipLabel(settings, socket)));
    }

    /// <summary>Présence explicite d'une image de puce contenant cette banque.</summary>
    internal static bool ProvidesBank(MachineConfiguration configuration, int bank) => ModelBPlusFunctions.IsModel(configuration) ? ModelBPlusFunctions.ProvidesBank(configuration, bank) : Read(configuration).IsChipBank(bank)
        && !string.IsNullOrWhiteSpace(configuration.Options.GetValueOrDefault(ChipField(Read(configuration), Read(configuration).ChipSocket(bank))));

    /// <summary>Lit une banque de la puce choisie ; une petite puce répète ses lignes d'adresse non décodées.</summary>
    internal static byte[] ReadBank(MachineConfiguration configuration, int bank)
    {
        if (ModelBPlusFunctions.IsModel(configuration)) return ModelBPlusFunctions.ChipBanks(configuration)[bank];
        var settings = Read(configuration);
        if (!ProvidesBank(configuration, bank)) throw new ArgumentException(nameof(bank));
        var bytes = File.ReadAllBytes(configuration.Options[ChipField(settings, settings.ChipSocket(bank))]);
        if (!AcceptsLength(settings, bytes.Length)) throw InvalidSize(settings, configuration.Options[ChipField(settings, settings.ChipSocket(bank))]);
        return ExtractBank(bytes, bank, settings);
    }

    private static byte[] ExtractBank(ReadOnlySpan<byte> bytes, int bank, SidewaysExpansionSettings settings)
    {
        var group = settings.ChipGroup(bank);
        var result = new byte[SidewaysExpansionConstants.BankBytes];
        for (var offset = 0; offset < result.Length; offset++) result[offset] = bytes[(group * SidewaysExpansionConstants.BankBytes + offset) % bytes.Length];
        return result;
    }

    private static InvalidDataException InvalidSize(SidewaysExpansionSettings settings, string path) =>
        new(ExceptionText.Get(SidewaysExpansionConstants.InvalidImageSize, path, settings.AriesB12 ? SidewaysExpansionConstants.AriesImageSizes : settings.RamRom ? SidewaysExpansionConstants.RamRomImageSizes : SidewaysExpansionConstants.EpromImageSizes));

    /// <summary>Capacités documentées des puces compatibles avec chaque adaptateur.</summary>
    internal static bool AcceptsLength(SidewaysExpansionSettings settings, long length) => settings.AriesB12 ? length is SidewaysExpansionConstants.MinimumRamRomImageBytes or SidewaysExpansionConstants.BankBytes : settings.RamRom
        ? length is SidewaysExpansionConstants.MinimumRamRomImageBytes or SidewaysExpansionConstants.BankBytes or SidewaysExpansionConstants.RamBytesPerModule
        : length is SidewaysExpansionConstants.RamBytesPerModule or SidewaysExpansionConstants.EpromBytes;

    /// <summary>Charge toutes les banques définies par une puce ; l'appelant ajoute les rôles non remplacés.</summary>
    internal static IReadOnlyDictionary<int, byte[]> ChipBanks(MachineConfiguration configuration)
    {
        if (ModelBPlusFunctions.IsModel(configuration)) return ModelBPlusFunctions.ChipBanks(configuration);
        var settings = Read(configuration);
        var banks = new Dictionary<int, byte[]>();
        for (var socket = 0; socket < settings.RomSocketCount; socket++)
        {
            var path = configuration.Options.GetValueOrDefault(ChipField(settings, socket));
            if (string.IsNullOrWhiteSpace(path)) continue;
            var bytes = File.ReadAllBytes(path);
            if (!AcceptsLength(settings, bytes.Length)) throw InvalidSize(settings, path);
            foreach (var bank in settings.BanksForSocket(socket)) banks.Add(bank, ExtractBank(bytes, bank, settings));
        }
        return banks;
    }

    /// <summary>Rôle de firmware existant remplacé par le contenu d'une puce explicitement choisie.</summary>
    internal static int? RoleBank(MachineConfiguration configuration, string field) => field switch
    {
        EmulatorConstants.BasicFirmware => NativeBank(configuration, DiskConstants.BasicBank),
        StorageConstants.DfsFirmware or FloppyExtensionConstants.IntelRom or FloppyExtensionConstants.WdRom => NativeBank(configuration, DiskConstants.DfsBank),
        NetworkConstants.Firmware => NativeBank(configuration, DiskConstants.NetworkBank),
        MemoryExtensionConstants.Firmware => NativeBank(configuration, MemoryExtensionConstants.FirmwareBank),
        _ => null
    };
}
