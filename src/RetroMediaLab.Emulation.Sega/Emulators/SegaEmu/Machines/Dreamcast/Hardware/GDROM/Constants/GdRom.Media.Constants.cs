namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;

internal static class GdRomMediaConstants
{
    internal const int DataSectorSize = 2048;
    internal const int RawSectorSize = 2352;
    internal const int HeaderlessSectorSize = 2340;
    internal const int SubchannelSize = 96;
    internal const uint FirstFad = 150;
    internal const uint HighDensityFirstFad = 45150;
    internal const uint HighDensityEndFad = 549300;
    internal const int MaximumTracks = 99;
    internal const int MinimumTrackNumber = 1;
    internal const int TocEntryCount = 102;
    internal const int TocFirstTrackIndex = 99;
    internal const int TocLastTrackIndex = 100;
    internal const int TocLeadOutIndex = 101;
    internal const uint LeadOutTrackNumber = 0xaa;
    internal const int FramesPerSecond = 75;
    internal const int SecondsPerMinute = 60;
}
