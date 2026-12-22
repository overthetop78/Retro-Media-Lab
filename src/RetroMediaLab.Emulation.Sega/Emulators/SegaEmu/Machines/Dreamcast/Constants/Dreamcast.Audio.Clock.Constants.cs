namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastAudioClockConstants
{
    internal const int AicaSampleCycles = 4535;
    internal const int AicaSamplesPerBatch = 16;
    internal const int AicaTick = AicaSampleCycles * AicaSamplesPerBatch;
    internal const int MainClock = 200_000_000;
}
