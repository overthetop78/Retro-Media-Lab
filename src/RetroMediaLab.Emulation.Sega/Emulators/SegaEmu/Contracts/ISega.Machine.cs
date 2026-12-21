using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;

internal interface ISegaMachine : IDisposable
{
    bool Has32X { get; }
    bool ConsolePausePressed { set; }
    bool ConsoleResetPressed { set; }
    Action? PollInput { get; set; }
    SegaInput Input { get; }
    Vdp Video { get; }
    BackupRam Backup { get; }
    RomInformation Information { get; }
    byte Hardware { get; }
    uint MasterClock { get; }
    uint FrameCycles { get; }
    double NominalFrameRate { get; }
    byte PicoPage { get; set; }
    Memory<byte> CdBackupRam { get; }
    Memory<byte> CdCartridgeRam { get; }
    int StateSize { get; }
    byte DetectedHardware { get; }
    byte Region { get; }
    void Reset(bool hard = true);
    int RunFrame(Span<short> audio, bool skipVideo = false);
    void SetAudioRate(int sampleRate, double frameRate = 0);
    void RefreshConfiguration(int overclockPercent = 100);
    void ConfigureInputPort(int port, byte system, byte padType);
    void MountDisc(string path);
    void UnmountDisc();
    int SaveState(Span<byte> state);
    int LoadState(Span<byte> state);
    string GetCompany();
    bool Load(string filename, ReadOnlySpan<byte> cartridgeImage = default);
    void GetRegion(bool detectFromHeader);
}
