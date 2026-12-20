using System.Security.Cryptography;
using RetroMediaLab.Emulation.Acorn.Common.Exceptions;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Constants;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Functions;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using MemoryExtensionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.MemoryExtensionConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;

/// <summary>Décrit les cartes mémoire et leurs prérequis sans modifier la capacité principale demandée.</summary>
internal static class MemoryExtensionFunctions
{
    /// <summary>Valide le choix de carte et le prérequis de RAM principale.</summary>
    internal static MemoryExtensionSettings Read(MachineConfiguration configuration)
    {
        var card = configuration.Options.GetValueOrDefault(MemoryExtensionConstants.CardOption, MemoryExtensionConstants.None);
        if (card is not (MemoryExtensionConstants.None or MemoryExtensionConstants.AriesB20 or MemoryExtensionConstants.Watford32)) throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration));
        var result = new MemoryExtensionSettings(card);
        if (result.Enabled && BbcMicroMemoryFunctions.MainBytes(configuration) != BbcMicroModelConstants.ThirtyTwoKibibytes)
            throw new ArgumentException(ExceptionText.Get(MemoryExtensionConstants.RequiresMainRam), nameof(configuration));
        return result;
    }

    /// <summary>Une carte et sa ROM dans le même cadre ; le chemin est conservé quand la carte est retirée.</summary>
    internal static EmulationSettingsBlock Describe(MachineConfiguration configuration)
    {
        var settings = Read(configuration);
        return new(MemoryExtensionConstants.Group, EmulationMachineTab.Extensions, MemoryExtensionConstants.Group,
        [
            new(MemoryExtensionConstants.CardOption, EmulationMachineTab.Extensions, MemoryExtensionConstants.Group, MemoryExtensionConstants.CardLabel, EmulationSettingsEditor.Selection, settings.Card,
                Choices(),
                IsEnabled: BbcMicroMemoryFunctions.MainBytes(configuration) == BbcMicroModelConstants.ThirtyTwoKibibytes,
                ExplanationResourceKey: MemoryExtensionConstants.Help, RequiresRestart: true, RefreshSettingsOnChange: true),
            new(MemoryExtensionConstants.Firmware, EmulationMachineTab.Extensions, MemoryExtensionConstants.Group, MemoryExtensionConstants.FirmwareLabel, EmulationSettingsEditor.Path,
                configuration.Options.GetValueOrDefault(MemoryExtensionConstants.Firmware), IsEnabled: settings.Enabled && !SidewaysExpansionFunctions.ProvidesBank(configuration, FirmwareBank(configuration)), IsVisible: settings.Enabled,
                ExplanationResourceKey: MemoryExtensionConstants.FirmwareHelp, DefaultFolderCategory: EmulationDefaultFolderCategory.Firmware, RequiresRestart: true)
        ]);
    }

    /// <summary>Capacité physique totale : mémoire principale plus carte, sans confondre leurs espaces d'adressage.</summary>
    internal static long TotalBytes(MachineConfiguration configuration) => BbcMicroMemoryFunctions.MainBytes(configuration) + Read(configuration).Bytes + SidewaysExpansionFunctions.Read(configuration).RamBytes;

    private static IReadOnlyList<EmulationSettingsChoice> Choices() =>
    [
        new(MemoryExtensionConstants.None, MemoryExtensionConstants.NoneLabel, NumericValue: 0),
        new(MemoryExtensionConstants.AriesB20, MemoryExtensionConstants.AriesLabel, NumericValue: MemoryExtensionConstants.AriesBytes),
        new(MemoryExtensionConstants.Watford32, MemoryExtensionConstants.WatfordLabel, NumericValue: MemoryExtensionConstants.WatfordBytes)
    ];

    /// <summary>Banque physique occupée par le logiciel de gestion dans le montage courant.</summary>
    internal static int FirmwareBank(MachineConfiguration configuration) => SidewaysExpansionFunctions.NativeBank(configuration, MemoryExtensionConstants.FirmwareBank);

    /// <summary>Annonce la destination au sélecteur ROM existant, dans le cadre de la carte d'extension.</summary>
    internal static FirmwareSlot Slot(MachineConfiguration configuration) => new(MemoryExtensionConstants.Firmware, string.Empty, MemoryExtensionConstants.FirmwareLabel,
        IsRequired: Read(configuration).Enabled, MachineIds: new HashSet<string> { configuration.Model.ToString() });

    /// <summary>Une ROM reconnue d'une autre carte mémoire n'est pas utilisable dans cette carte.</summary>
    internal static EmulationFirmwareCandidate Destination(MachineConfiguration configuration, EmulationFirmwareCandidate candidate)
    {
        var known = AcornFirmware.BySha1.GetValueOrDefault(candidate.Id.Split(':')[0]);
        return known?.Category == FirmwareCategory.MemoryExtension && known.Name != Read(configuration).FirmwareName
            ? candidate with { Compatibility = EmulationFirmwareCompatibility.Incompatible } : candidate;
    }

    /// <summary>Refuse un MOS connu trop ancien sans transformer le catalogue d'empreintes en liste blanche.</summary>
    internal static void ValidateMos(MachineConfiguration configuration, ReadOnlySpan<byte> mos)
    {
        if (!Read(configuration).Enabled) return;
        var known = AcornFirmware.BySha1.GetValueOrDefault(Convert.ToHexString(SHA1.HashData(mos)));
        if (known is { Category: FirmwareCategory.OperatingSystem, Version: not null }
            && Version.TryParse(known.Version, out var version) && version < Version.Parse(MemoryExtensionConstants.RequiredMosVersion))
            throw new ArgumentException(ExceptionText.Get(MemoryExtensionConstants.RequiresMos), nameof(configuration));
    }

    /// <summary>Conserve les emplacements BASIC/DFS/NFS et refuse une collision plutôt qu'un remplacement silencieux.</summary>
    internal static void AddFirmware(MachineConfiguration configuration, IDictionary<int, byte[]> banks)
    {
        var settings = Read(configuration);
        if (!settings.Enabled) return;
        var rom = SidewaysExpansionFunctions.ProvidesBank(configuration, FirmwareBank(configuration)) && banks.TryGetValue(FirmwareBank(configuration), out var chip) ? chip : FirmwareFunctions.Read(configuration, MemoryExtensionConstants.Firmware);
        var known = AcornFirmware.BySha1.GetValueOrDefault(Convert.ToHexString(SHA1.HashData(rom.AsSpan(0, rom.Length / 2))))
            ?? AcornFirmware.BySha1.GetValueOrDefault(Convert.ToHexString(SHA1.HashData(rom)));
        if (known is not null && (known.Category != FirmwareCategory.MemoryExtension || known.Name != settings.FirmwareName))
            throw new EmulationException(ErrorCategory.Firmware, ErrorCode.FirmwareInvalid,
                ExceptionText.Get(MemoryExtensionConstants.FirmwareMismatch, known.Name, FirmwareBank(configuration), settings.FirmwareName), isLocalized: true);
        if (SidewaysExpansionFunctions.ProvidesBank(configuration, FirmwareBank(configuration))) { banks[FirmwareBank(configuration)] = rom; return; }
        if (!banks.TryAdd(FirmwareBank(configuration), rom))
            throw new EmulationException(ErrorCategory.Firmware, ErrorCode.FirmwareInvalid,
                ExceptionText.Get(MemoryExtensionConstants.FirmwareBankOccupied, FirmwareBank(configuration), settings.FirmwareName), isLocalized: true);
    }
}
