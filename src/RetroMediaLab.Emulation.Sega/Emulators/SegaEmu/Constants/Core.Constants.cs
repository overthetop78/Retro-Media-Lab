using RetroMediaLab.Emulation.Sega.Emulators.Common.Interop.Contracts;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

internal static class CoreConstants
{
    internal const string Id = "segaemu";
    internal const string DisplayName = "SegaEmu";
    internal const string Version = "1.0.0";
    internal static IReadOnlyList<string> Extensions { get; } = [".32x", ".m3u", ".mdx", ".md", ".smd", ".gen", ".bin", ".cue", ".cdi", ".iso", ".chd", ".gdi", ".mds", ".ccd", ".bms", ".sms", ".mv", ".gg", ".sg", ContentConstants.Sc3000SourceExtension, ".68k", ".sgd", ".wav", ".sf", ".sf7"];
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
        MachineOptions: MachineOptionConstants.All,
        PrepareContent: Functions.ContentFunctions.Prepare);
}
