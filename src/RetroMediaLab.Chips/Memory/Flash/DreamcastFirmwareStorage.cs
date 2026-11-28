using System.IO;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Memory.Flash;

public static class DreamcastFirmwareStorage
{
    public delegate void FirmwareReset(Span<byte> rom);

    public sealed record Bindings(
        Func<Configuration> ReadSettings,
        Func<string, string, string?> FindFlash,
        Func<string, string, string> GetFlashSavePath,
        Func<string> GetArcadeFlashPath,
        Func<string, string> GetFileBasename,
        Func<string, byte[]?> LoadResource,
        Action<DreamcastFirmwareFlash> SetFirmwareFlash,
        FirmwareReset ResetFirmware);

    public readonly record struct Configuration(
        int Region, int Language, int Broadcast, string IspUsername,
        string FileName, string GameId, int MultiboardSlaves,
        bool NaomiSlave, bool DrivingSimSlave, bool GgpoEnabled,
        Memory<byte> BiosDigest, Memory<byte> NvMemoryDigest, Memory<byte> NvMemory2Digest);

    public static void Bind(Bindings bindings)
    {
        DreamcastNvMemory.Bind(new(
            () =>
            {
                Configuration settings = bindings.ReadSettings();
                return new(settings.Region, settings.Language, settings.Broadcast, settings.IspUsername,
                    settings.FileName, settings.GameId, settings.MultiboardSlaves,
                    settings.NaomiSlave, settings.DrivingSimSlave, settings.GgpoEnabled,
                    settings.BiosDigest, settings.NvMemoryDigest, settings.NvMemory2Digest);
            },
            bindings.FindFlash, bindings.GetFlashSavePath, bindings.GetArcadeFlashPath,
            bindings.GetFileBasename, bindings.LoadResource,
            flash => bindings.SetFirmwareFlash(new DreamcastFirmwareFlash(flash)),
            bindings.ResetFirmware.Invoke));
    }

    public static bool LoadFiles() => DreamcastNvMemory.LoadFiles();
    public static void SaveFiles() => DreamcastNvMemory.SaveFiles();
    public static bool LoadHle() => DreamcastNvMemory.LoadHle();
    public static void Serialize(BinaryWriter writer) => DreamcastNvMemory.Serialize(writer);
    public static void Deserialize(BinaryReader reader) => DreamcastNvMemory.Deserialize(reader);
}

public readonly struct DreamcastFirmwareFlash
{
    private readonly DreamcastMemoryChip _chip;

    internal DreamcastFirmwareFlash(DreamcastMemoryChip chip) => _chip = chip;

    public byte Read8(uint address) => _chip.Read8(address);
    public Span<byte> Data => _chip.Data;
    public const int PartitionCount = DreamcastFlashChip.PartitionCount;

    public void GetPartitionInfo(int partition, out int offset, out int size) =>
        ((DreamcastFlashChip)_chip).GetPartitionInfo(partition, out offset, out size);

    public bool TryReadSystemSettings(Span<byte> destination)
    {
        var configuration = new DreamcastFlashSystemConfiguration();
        int result = ((DreamcastFlashChip)_chip).ReadBlock(
            DreamcastFlashChip.UserPartition, DreamcastFlashChip.UserSystemConfiguration, ref configuration);
        if (result == 0)
            return false;

        MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(in configuration, 1))
            .Slice(sizeof(ushort), 8).CopyTo(destination);
        return true;
    }
}
