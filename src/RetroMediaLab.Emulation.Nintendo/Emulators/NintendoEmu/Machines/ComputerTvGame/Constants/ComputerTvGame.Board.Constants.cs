namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants;

internal static class ComputerTvGameBoardConstants
{
    internal const int RomSize = 4096;
    internal const int ProgramSize = 3072;
    internal const int RamSize = 256;
    internal const int VideoRamSize = 512;
    internal const int FrameRate = 60;
    internal const int SampleRate = 44100;
    internal const int SamplesPerFrame = SampleRate / FrameRate;
    // Cadence effective du pilote cothello de MAME : elle inclut implicitement
    // les attentes vidéo non documentées et ne représente pas l'oscillateur.
    internal const int EffectiveCpuClockHz = 750000;
    internal const int BeeperBaseHz = 3500;
    internal const int BeeperDurationCycles = EffectiveCpuClockHz * 80 / 1000;
    internal const short BeeperAmplitude = 4096;
    internal const int BytesPerPixel = 4;
    internal const float AspectRatio = 4f / 3f;
}
