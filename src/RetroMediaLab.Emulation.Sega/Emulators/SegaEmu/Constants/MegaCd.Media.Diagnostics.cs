namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

internal static class MegaCdMediaDiagnostics
{
    internal const string DvdProfile = "DVD";
    internal const string GdRomProfile = "Dreamcast GD-ROM";
    internal const string CdProfileRequired = "The Mega-CD drive requires a CD profile.";
    internal const string InvalidTrackLayout = "A Mega-CD disc needs a first data track and at most 99 tracks.";
    internal const string HeaderTooLong = "The disc header exceeds a user-data sector.";
    internal const string ContextTooShort = "SCD context buffer is too short.";
    internal const string InvalidContext = "Invalid SCD context or CDC hardware profile.";
}
