using RetroMediaLab.Emulation.Sega.Emulators.Common.Interop.Contracts;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

internal static class CoreConstants
{
    internal const string Id = "segaemu";
    internal const string DisplayName = "SegaEmu";
    internal const string Version = "1.0.0";
    internal static IReadOnlyList<string> Extensions { get; } =
    [
        ContentConstants.ThirtyTwoXExtension, ContentConstants.M3uExtension, ContentConstants.MdxExtension,
        ContentConstants.MdExtension, ContentConstants.SmdExtension, ContentConstants.GenExtension,
        ContentConstants.BinExtension, ContentConstants.CueExtension, ContentConstants.CdiExtension,
        ContentConstants.IsoExtension, ContentConstants.ChdExtension, ContentConstants.GdiExtension,
        ContentConstants.MdsExtension, ContentConstants.CcdExtension, ContentConstants.BmsExtension,
        ContentConstants.SmsExtension, ContentConstants.MvExtension, ContentConstants.GgExtension,
        ContentConstants.SgExtension, ContentConstants.ScExtension, ContentConstants.M68kExtension,
        ContentConstants.SgdExtension, ContentConstants.WavExtension, ContentConstants.SfExtension,
        ContentConstants.Sf7Extension
    ];
    internal static IReadOnlySet<string> MachineIds { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        ModelConstants.Sg1000, ModelConstants.Sc3000, ModelConstants.MarkIII, ModelConstants.MasterSystem, ModelConstants.MasterSystemII,
        ModelConstants.GameGear, ModelConstants.MegaDrive, ModelConstants.MegaDriveII, ModelConstants.MegaCd, ModelConstants.MegaCdSecond, ModelConstants.Pico, ModelConstants.ThirtyTwoX,
        ModelConstants.MegaCdThirtyTwoX, ModelConstants.Saturn, ModelConstants.Sf7000, ModelConstants.Dreamcast
    };
    internal static CoreDefinition Definition { get; } = new(
        Id, DisplayName, "retromedialab.emulation.sega.dll",
        Extensions, null,
        OptionConstants.All,
        FirmwareConstants.All,
        new(Id, DisplayName, "Emulation.Emulator.segaemu.Description", MachineIds),
        MachineOptions: MachineOptionConstants.All);
}
