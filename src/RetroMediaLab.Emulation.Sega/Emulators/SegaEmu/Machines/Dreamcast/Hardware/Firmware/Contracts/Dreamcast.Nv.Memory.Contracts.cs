using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal static unsafe partial class DreamcastNvMemory
{
    public static partial void Init();
    public static partial void Term();
    public static partial void Reset();

    internal static partial void Serialize(BinaryWriter writer);
    internal static partial void Deserialize(BinaryReader reader);

    public static partial uint ReadFlash(uint address, uint size);
    public static partial void WriteFlash(uint address, uint data, uint size);
    internal static partial Span<byte> GetFlashData();

    public static partial uint ReadBios(uint address, uint size);
    public static partial void WriteAwBios(uint address, uint data, uint size);
    internal static partial Span<byte> GetBiosData();

    internal static partial bool LoadFiles();
    internal static partial void SaveFiles();
    internal static partial bool LoadHle();

    internal delegate void FirmwareReset(Span<byte> rom);

    internal sealed record Bindings(
        Func<Configuration> ReadSettings,
        Func<string, string, string?> FindFlash,
        Func<string, string, string> GetFlashSavePath,
        Func<string> GetArcadeFlashPath,
        Func<string, string> GetFileBasename,
        Func<string, byte[]?> LoadResource,
        Action<DreamcastMemoryChip> SetFirmwareFlash,
        FirmwareReset ResetFirmware);

    internal readonly record struct Configuration(
        int Region, int Language, int Broadcast, string IspUsername,
        string FileName, string GameId, int MultiboardSlaves,
        bool NaomiSlave, bool DrivingSimSlave, bool GgpoEnabled,
        Memory<byte> BiosDigest, Memory<byte> NvMemoryDigest, Memory<byte> NvMemory2Digest);
}
