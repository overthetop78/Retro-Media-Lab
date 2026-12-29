namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastStorageConstants
{
    internal const string RtcFileName = "rtc.bin";
    internal const int RtcFileVersion = 1;
    internal const int RtcFileSize = sizeof(int) + sizeof(uint) + sizeof(long);
    internal const string VmuA1Suffix = "_vmu_save_A1.bin";
}
