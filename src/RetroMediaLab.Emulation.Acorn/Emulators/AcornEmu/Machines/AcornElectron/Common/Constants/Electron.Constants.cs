namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Common.Constants;

internal static class ElectronConstants
{
    internal const int CpuClock = 2000000;
    internal const int RamBytes = 32768;
    internal const int RamOddColumnMask = 0x80;
    internal const int RomBytes = 16384;
    internal const int CombinedRomBytes = RomBytes * 2;
    internal const int PagedRomStart = 0x8000;
    internal const int MosStart = 0xc000;
    internal const int IoStart = 0xfc00;
    internal const int IoEnd = 0xff00;
    internal const int UlaStart = 0xfe00;
    internal const int KeyboardPage = 8;
    internal const int KeyboardPageMirror = 9;
    internal const int BasicPage = 10;
    internal const int BasicPageMirror = 11;
    internal const int KeyboardLines = 14;
    internal const int KeyboardBits = 4;
    internal const byte UnconnectedBus = 0xff;
    internal const int TapeSpaceFrequency = 1200;
    internal const int TapeMarkFrequency = 2400;
    internal const int SlowClockCycles = 2;
    internal const int AudioSampleRate = 48000;
    internal const int SoundClockDivider = 16;
}
