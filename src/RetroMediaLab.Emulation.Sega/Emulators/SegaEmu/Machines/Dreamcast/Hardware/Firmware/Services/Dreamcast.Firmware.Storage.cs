using System.Buffers.Binary;
using System.IO;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal sealed class DreamcastFirmwareStorage
{
    private readonly DreamcastNvMemory _memory;
    internal DreamcastFirmwareStorage(DreamcastNvMemory memory) => _memory = memory;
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

    public void Bind(Bindings bindings)
    {
        _memory.Bind(new(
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

    public bool LoadFiles() => _memory.LoadFiles();
    public void SaveFiles() => _memory.SaveFiles();
    public bool LoadHle() => _memory.LoadHle();
    public void Serialize(BinaryWriter writer) => _memory.Serialize(writer);
    public void Deserialize(BinaryReader reader) => _memory.Deserialize(reader);
}

internal readonly struct DreamcastFirmwareFlash
{
    private readonly DreamcastMemoryChip _chip;

    internal DreamcastFirmwareFlash(DreamcastMemoryChip chip) => _chip = chip;

    public byte Read8(uint address) => _chip.Read8(address);
    public Span<byte> Data => _chip.Data;
    public const int PartitionCount = DreamcastFlashChip.PartitionCount;

    public bool CanProgram(uint offset, uint size)
    {
        ulong end = (ulong)offset + size;
        GetPartitionInfo(DreamcastFlashChip.FactoryPartition, out int factory, out int length);
        return end <= (uint)Data.Length
            && (size == 0 || end <= (uint)factory || offset >= (uint)(factory + length));
    }

    public void GetPartitionInfo(int partition, out int offset, out int size) =>
        ((DreamcastFlashChip)_chip).GetPartitionInfo(partition, out offset, out size);

    public bool TryWriteBroadbandIpv4(uint address, uint mask, uint broadcast, uint gateway) =>
        TryWriteBroadbandSettings(DreamcastFlashBbaBlock.StaticMethod,
            (NetworkBytes(address), NetworkBytes(mask), NetworkBytes(broadcast), NetworkBytes(gateway)));

    public bool TryWriteBroadbandDhcp() => TryWriteBroadbandSettings(DreamcastFlashBbaBlock.DhcpMethod, null);

    private static uint NetworkBytes(uint value) => BitConverter.IsLittleEndian ? BinaryPrimitives.ReverseEndianness(value) : value;

    private unsafe bool TryWriteBroadbandSettings(byte method, (uint Address, uint Mask, uint Broadcast, uint Gateway)? ipv4)
    {
        if (_chip is not DreamcastFlashChip flash)
            return false;

        const int partition = DreamcastFlashChip.UserPartition;
        const int blockId = DreamcastFlashChip.UserBba;
        DreamcastFlashBbaBlock block = default;
        bool valid = flash.ReadBlock(partition, blockId, ref block) != 0
            && new ReadOnlySpan<byte>(block.Sega, 4).SequenceEqual("SEGA"u8);
        if (!valid)
        {
            block = default;
            "SEGA"u8.CopyTo(new Span<byte>(block.Sega, 4));
            block.Netmask = NetworkBytes(0xffffff00);
        }
        else if (block.Method == method && (ipv4 is null ||
            ipv4.Value == (block.IpAddress, block.Netmask, block.Broadcast, block.Gateway)))
        {
            return true;
        }

        block.Method = method;
        if (ipv4 is { } settings)
            (block.IpAddress, block.Netmask, block.Broadcast, block.Gateway) = settings;
        return flash.WriteBlock(partition, blockId, in block) == 1;
    }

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
