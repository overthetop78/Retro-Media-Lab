namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal sealed unsafe partial class DreamcastNvMemory
{

    internal delegate void FirmwareReset(Span<byte> rom);

    internal sealed record Bindings(
        Func<Configuration> ReadSettings,
        Func<string, string, string?> FindFlash,
        Func<string, string, string> GetFlashSavePath,
        Action<DreamcastMemoryChip> SetFirmwareFlash,
        FirmwareReset ResetFirmware);

    internal readonly record struct Configuration(
        int Region, int Language, int Broadcast, string IspUsername);
}
