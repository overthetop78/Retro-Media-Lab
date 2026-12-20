using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Enums;
using Pcf8583 = RetroMediaLab.Chips.Timers.Philips.PCF85xx.PCF8583.Services.Pcf8583;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.Archimedes.Board.Constants;

/// <summary>Paramètres initiaux de la RAM sauvegardée, et non firmware embarqué.
/// Valeurs des CMOS aa310 Arthur/RISC OS 2/RISC OS 3, séparées des registres PCF8583.
/// L'OS adresse ses octets depuis &amp;40, puis reprend à &amp;10 après &amp;FF.</summary>
internal static class ArchimedesCmosConstants
{
    private const int ConfigurationStart = 0x40;
    private const int FilingConfigurationStart = 0xc4;
    private const int AdfsBuffers = 0xc9;
    private const int CurrentYear = 0xc0;
    private const int CurrentCentury = 0xc1;
    private const int YearsPerCentury = 100;
    private const int Checksum = 0x3f;
    private const int ShiftCapsMode = 0x4b;
    private const int NetFilerOptions = 0x51;
    private const int FileSwitchOptions = 0x5c;
    private const int ConfiguredLanguage = 0xf9;
    private const int ConfiguredCountry = 0xfa;
    private const byte BritishCountry = 1;
    private const byte EarlyDesktopLanguage = 3;
    private const byte RiscOs3DesktopLanguage = 10;
    private const byte RiscOs2ReferenceYear = 88;
    private const byte RiscOs3ReferenceYear = 92;
    private const byte ReferenceCentury = 19;
    private const byte NetFilerLibrary = 2;
    private const byte RiscOs3CapsMode = 0x50;
    private const byte RiscOs3FileSwitch = 1;
    private const byte RiscOs3Checksum = 0x6d;
    private const int SuffixStart = 0x12;
    private const int AdfsDrives = 0xc7;
    private const int DefaultFloppyDrives = 1;
    private const int St506CountShift = 3;
    private const byte IdeDriveMask = 0xc0;

    // Station/serveurs, ADFS, TV, clavier, répétition, imprimante et format série.
    private static ReadOnlySpan<byte> CommonConfiguration =>
        [0, 0xfe, 0, 0xeb, 0, 8, 0, 0, 0, 0, 0x10, 0x60, 0x20, 8, 10, 0x2c, 0x80, 0];

    // Dump, moniteur, fontes, un lecteur ADFS, buffers, tailles écran/système/sprites et son.
    private static ReadOnlySpan<byte> EarlyFilingConfiguration =>
        [0, 1, 6, 1, 0xff, 0, 8, 0xff, 0xff, 0xff, 0, 0, 0, 0, 2, 1, 0xf0];
    private static ReadOnlySpan<byte> RiscOs3FilingConfiguration =>
        [4, 0xfd, 8, 1, 0xff, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0xf0];
    private static ReadOnlySpan<byte> RiscOs3Suffix => [3, 0x14, 0, 0x6f, 0x40];

    private static readonly byte[] ArthurRam = Build(Arm26CmosProfile.Arthur);
    private static readonly byte[] RiscOs2Ram = Build(Arm26CmosProfile.RiscOs2);
    private static readonly byte[] RiscOs3Ram = Build(Arm26CmosProfile.RiscOs3);

    internal static ReadOnlySpan<byte> Reference(Arm26CmosProfile profile) => profile switch
    {
        Arm26CmosProfile.Arthur => ArthurRam,
        Arm26CmosProfile.RiscOs2 => RiscOs2Ram,
        Arm26CmosProfile.RiscOs3 => RiscOs3Ram,
        _ => throw new ArgumentOutOfRangeException(nameof(profile))
    };

    /// <summary>Une nouvelle pile CMOS reçoit l'année complète cohérente avec le compteur matériel.
    /// Les restaurations utilisateur n'appellent pas cette création de paramètres initiaux.</summary>
    internal static byte[] Create(Arm26CmosProfile profile, DateTime time,
        int floppyDrives = DefaultFloppyDrives, int st506Drives = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(floppyDrives);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(floppyDrives, ArchimedesBoardConstants.FloppyDrives);
        ArgumentOutOfRangeException.ThrowIfNegative(st506Drives);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(st506Drives, ArchimedesBoardConstants.HardDiskDrives);
        var ram = Reference(profile).ToArray();
        var year = (byte)(time.Year % YearsPerCentury);
        var century = (byte)(time.Year / YearsPerCentury);
        var adjustment = year - ram[CurrentYear - Pcf8583.NonvolatileRamStart] + century - ram[CurrentCentury - Pcf8583.NonvolatileRamStart];
        ram[CurrentYear - Pcf8583.NonvolatileRamStart] = year;
        ram[CurrentCentury - Pcf8583.NonvolatileRamStart] = century;
        var previousDrives = ram[AdfsDrives - Pcf8583.NonvolatileRamStart];
        var drives = (byte)((previousDrives & IdeDriveMask) | floppyDrives | st506Drives << St506CountShift);
        ram[AdfsDrives - Pcf8583.NonvolatileRamStart] = drives;
        adjustment += drives - previousDrives;
        if (profile == Arm26CmosProfile.RiscOs3)
            ram[Checksum - Pcf8583.NonvolatileRamStart] = unchecked((byte)(ram[Checksum - Pcf8583.NonvolatileRamStart] + adjustment));
        return ram;
    }

    private static byte[] Build(Arm26CmosProfile profile)
    {
        var ram = new byte[Pcf8583.NonvolatileRamLength];
        CommonConfiguration.CopyTo(ram.AsSpan(ConfigurationStart - Pcf8583.NonvolatileRamStart));
        EarlyFilingConfiguration.CopyTo(ram.AsSpan(FilingConfigurationStart - Pcf8583.NonvolatileRamStart));
        ram[ConfiguredLanguage - Pcf8583.NonvolatileRamStart] = EarlyDesktopLanguage;
        ram[ConfiguredCountry - Pcf8583.NonvolatileRamStart] = BritishCountry;
        if (profile == Arm26CmosProfile.Arthur) return ram;
        ram[NetFilerOptions - Pcf8583.NonvolatileRamStart] = NetFilerLibrary;
        ram[CurrentCentury - Pcf8583.NonvolatileRamStart] = ReferenceCentury;
        if (profile == Arm26CmosProfile.RiscOs2)
        {
            ram[CurrentYear - Pcf8583.NonvolatileRamStart] = RiscOs2ReferenceYear;
            ram[FilingConfigurationStart - Pcf8583.NonvolatileRamStart] = RiscOs3FilingConfiguration[0];
            // Le deuxième octet des buffers est commun aux paramètres de RISC OS 2 et 3.
            ram[AdfsBuffers - Pcf8583.NonvolatileRamStart] = RiscOs3FilingConfiguration[AdfsBuffers - FilingConfigurationStart];
            return ram;
        }
        RiscOs3FilingConfiguration.CopyTo(ram.AsSpan(FilingConfigurationStart - Pcf8583.NonvolatileRamStart));
        RiscOs3Suffix.CopyTo(ram.AsSpan(SuffixStart - Pcf8583.NonvolatileRamStart));
        ram[CurrentYear - Pcf8583.NonvolatileRamStart] = RiscOs3ReferenceYear;
        ram[ShiftCapsMode - Pcf8583.NonvolatileRamStart] = RiscOs3CapsMode;
        ram[FileSwitchOptions - Pcf8583.NonvolatileRamStart] = RiscOs3FileSwitch;
        ram[ConfiguredLanguage - Pcf8583.NonvolatileRamStart] = RiscOs3DesktopLanguage;
        ram[Checksum - Pcf8583.NonvolatileRamStart] = RiscOs3Checksum;
        return ram;
    }
}
