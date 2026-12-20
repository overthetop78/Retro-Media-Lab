using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using FloppyExtensionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.FloppyExtensionConstants;
using StorageConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.StorageConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;

/// <summary>Description et autorisations de l'extension machine ; aucun réglage indépendant par lecteur.</summary>
internal static class FloppyExtensionFunctions
{
    /// <summary>Contrôleur actif commun aux deux lecteurs.</summary>
    internal static bool UsesWd1770(MachineConfiguration configuration) => ModelBPlusFunctions.IsModel(configuration) || configuration.Options.GetValueOrDefault(StorageConstants.ControllerOption, StorageConstants.Intel8271) == StorageConstants.AcornWd1770;

    /// <summary>Présence de la carte double, distincte de son commutateur de sélection.</summary>
    internal static bool HasSolidisk(MachineConfiguration configuration) => bool.Parse(configuration.Options.GetValueOrDefault(FloppyExtensionConstants.Solidisk, bool.FalseString));

    /// <summary>Champ ROM correspondant au commutateur commun.</summary>
    internal static string ActiveRom(MachineConfiguration configuration) => UsesWd1770(configuration) ? FloppyExtensionConstants.WdRom : FloppyExtensionConstants.IntelRom;

    /// <summary>Autorise les deux champs avec Solidisk, sinon seulement celui du contrôleur sélectionné.</summary>
    internal static bool Allows(MachineConfiguration configuration, string field) => ModelBPlusFunctions.IsModel(configuration) ? field == FloppyExtensionConstants.WdRom : HasSolidisk(configuration) || field == ActiveRom(configuration);

    /// <summary>Relit l'ancien champ unique uniquement avant l'enregistrement des nouveaux champs séparés.</summary>
    internal static string RomPath(MachineConfiguration configuration, string field)
    {
        if (configuration.Options.TryGetValue(field, out var path)) return path;
        return !configuration.Options.ContainsKey(FloppyExtensionConstants.IntelRom) && !configuration.Options.ContainsKey(FloppyExtensionConstants.WdRom)
            && field == ActiveRom(configuration) ? configuration.Options.GetValueOrDefault(StorageConstants.DfsFirmware, string.Empty) : string.Empty;
    }

    /// <summary>Une ROM sélectionnée installe l'interface même sans lecteur connecté.</summary>
    internal static bool HasInterface(MachineConfiguration configuration) => ModelBPlusFunctions.IsModel(configuration) || !string.IsNullOrWhiteSpace(RomPath(configuration, ActiveRom(configuration)));

    /// <summary>Déclare la carte, son commutateur et ses deux ROM externes dans Extensions.</summary>
    internal static EmulationSettingsBlock Describe(MachineConfiguration configuration) => new(FloppyExtensionConstants.Group, EmulationMachineTab.Extensions, FloppyExtensionConstants.Group,
    [
        new(StorageConstants.ControllerOption, EmulationMachineTab.Extensions, FloppyExtensionConstants.Group, StorageConstants.InterfaceResource, EmulationSettingsEditor.Selection,
            UsesWd1770(configuration) ? StorageConstants.AcornWd1770 : StorageConstants.Intel8271,
            [new(StorageConstants.Intel8271, string.Empty, StorageConstants.Intel8271Display), new(StorageConstants.AcornWd1770, string.Empty, StorageConstants.Wd1770Display)],
            IsEnabled: !ModelBPlusFunctions.IsModel(configuration), RequiresRestart: true, RefreshSettingsOnChange: true, UseRadioButtons: true),
        RomField(configuration, FloppyExtensionConstants.IntelRom, FloppyExtensionConstants.IntelRomLabel),
        RomField(configuration, FloppyExtensionConstants.WdRom, FloppyExtensionConstants.WdRomLabel),
        new(FloppyExtensionConstants.Solidisk, EmulationMachineTab.Extensions, FloppyExtensionConstants.Group, FloppyExtensionConstants.SolidiskLabel, EmulationSettingsEditor.Toggle,
            HasSolidisk(configuration).ToString(), EnabledValue: bool.TrueString, DisabledValue: bool.FalseString,
            IsVisible: !ModelBPlusFunctions.IsModel(configuration), RefreshSettingsOnChange: true, RequiresRestart: true)
    ]);

    /// <summary>Décrit un chemin conservé même lorsque son contrôleur n'est pas autorisé.</summary>
    private static EmulationSettingsField RomField(MachineConfiguration configuration, string field, string label) => new(
        field, EmulationMachineTab.Extensions, FloppyExtensionConstants.Group, label, EmulationSettingsEditor.Path, RomPath(configuration, field),
        IsVisible: !ModelBPlusFunctions.IsModel(configuration) || field != FloppyExtensionConstants.IntelRom, IsEnabled: Allows(configuration, field) && !SidewaysExpansionFunctions.ProvidesBank(configuration, SidewaysExpansionFunctions.NativeBank(configuration, Machines.BbcMicro.Common.Constants.DiskConstants.DfsBank)), DefaultFolderCategory: EmulationDefaultFolderCategory.Firmware, RequiresRestart: true);

    /// <summary>Annonce les deux destinations au gestionnaire existant, même lorsqu'un champ est grisé.</summary>
    internal static IReadOnlyList<FirmwareSlot> Slots(MachineConfiguration configuration) =>
    [
        new(FloppyExtensionConstants.IntelRom, string.Empty, FloppyExtensionConstants.IntelRomLabel, IsRequired: StorageFunctions.NeedsDiskRom(configuration) && !UsesWd1770(configuration), MachineIds: new HashSet<string> { configuration.Model.ToString() }),
        new(FloppyExtensionConstants.WdRom, string.Empty, FloppyExtensionConstants.WdRomLabel, IsRequired: StorageFunctions.NeedsDiskRom(configuration) && UsesWd1770(configuration), MachineIds: new HashSet<string> { configuration.Model.ToString() })
    ];

    /// <summary>Projette une identité disque vers chaque interface sans changer sa compatibilité avec la machine.</summary>
    internal static IReadOnlyList<EmulationFirmwareCandidate> Destinations(EmulationFirmwareCandidate candidate)
    {
        var identity = candidate.Id.Split(':')[0];
        var known = AcornFirmware.BySha1.GetValueOrDefault(identity);
        return new[] { FloppyExtensionConstants.IntelRom, FloppyExtensionConstants.WdRom }.Select(field => candidate with
        {
            Id = candidate.Id + ":" + field,
            DestinationFieldId = field,
            Compatibility = known is { DiskController: not FirmwareDiskController.Unknown }
                && !known.DiskController.HasFlag(field == FloppyExtensionConstants.IntelRom ? FirmwareDiskController.Intel8271 : FirmwareDiskController.AcornWd1770)
                ? EmulationFirmwareCompatibility.Incompatible : candidate.Compatibility
        }).ToArray();
    }
}
