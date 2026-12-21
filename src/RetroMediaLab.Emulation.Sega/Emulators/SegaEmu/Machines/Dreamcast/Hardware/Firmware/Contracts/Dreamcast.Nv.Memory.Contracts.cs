using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal sealed unsafe partial class DreamcastNvMemory
{
    public partial void Init();
    public partial void Term();
    public partial void Reset();

    internal partial void Serialize(BinaryWriter writer);
    internal partial void Deserialize(BinaryReader reader);

    public partial uint ReadFlash(uint address, uint size);
    public partial void WriteFlash(uint address, uint data, uint size);
    internal partial Span<byte> GetFlashData();

    public partial uint ReadBios(uint address, uint size);
    public partial void WriteAwBios(uint address, uint data, uint size);
    internal partial Span<byte> GetBiosData();

    internal partial bool LoadFiles();
    internal partial void SaveFiles();
    internal partial bool LoadHle();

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
