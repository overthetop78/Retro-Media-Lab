using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using RetroMediaLab.Chips.Controllers.Sega.Modem;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Dreamcast.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Bba;

internal static unsafe partial class BroadbandAdapter
{
    private const int RxQueueMax = 64;
    private const int RxPollCycles = Sh4Scheduler.MainClock / 1000;
    private const int MaxEthernetFrameSize = 1514;
    private const uint GapsBridge = 0x001400;
    private const int GapsBridgeSize = 0x200;
    private const uint GapsPciConfig = 0x001600;
    private const int GapsPciConfigSize = 0x100;
    private const uint GapsRtlRegisters = 0x001700;
    private const int GapsRtlRegistersSize = 0x100;
    private const uint GapsRamBase = 0x840000;
    private const uint GapsRamBaseMask = 0xff0000;
    private const int GapsRamSize = 0x8000;
    private const uint GapsRamMask = GapsRamSize - 1;
    private const uint GapsInterruptEnable = 0x14;
    private const uint GapsReset = 0x18;
    private const uint GapsDmaOffset = 0x2c;
    internal const uint GapsDmaBase = 0x28;

    private static Rtl8139State? _device;
    private static byte[]? _macAddress;

    internal static void ConfigureMacAddress(ReadOnlySpan<byte> address)
    {
        if (!address.IsEmpty && (address.Length != 6 || (address[0] & 1) != 0 || !address.ContainsAnyExcept((byte)0)))
            throw new ArgumentException("A nonzero unicast Ethernet address is required.", nameof(address));
        _macAddress = address.IsEmpty ? null : address.ToArray();
    }
    private static readonly object RxLock = new();
    private static readonly Queue<byte[]> RxQueue = new();
    private static bool _rxPending;
    private static int _rxSchedulerId = -1;
    private static readonly byte[] Ram = new byte[GapsRamSize];
    private static readonly byte[] Registers = new byte[GapsBridgeSize];
    private static uint _dmaOffset;
    private static bool _interruptPending;

    private static int DeliverReceive(int tag, int cycles, int jitter, nint argument)
    {
        if (Volatile.Read(ref _rxPending) && _device is { } device)
        {
            lock (RxLock)
            {
                while (RxQueue.TryPeek(out byte[]? packet) && Rtl8139Controller.CanReceive(device))
                {
                    Rtl8139Controller.Receive(device, packet);
                    RxQueue.Dequeue();
                }
                Volatile.Write(ref _rxPending, RxQueue.Count != 0);
            }
        }
        return RxPollCycles;
    }

    private static void ClearReceive()
    {
        lock (RxLock)
        {
            RxQueue.Clear();
            Volatile.Write(ref _rxPending, false);
        }
    }

    private static void SetInterrupt()
    {
        if (_interruptPending && Registers[GapsInterruptEnable] != 0)
            HollyInterruptController.RaiseInterrupt(HollyInterruptId.ExpPci);
        else
            HollyInterruptController.CancelInterrupt(HollyInterruptId.ExpPci);
    }

    internal static void SetPciIrq(Rtl8139PciDevice device, int level)
    {
        _interruptPending = level != 0;
        SetInterrupt();
    }

    private static void Init()
    {
        _device = Rtl8139Controller.Init(new Rtl8139NicConfig(_macAddress ?? [0x0c, 0x0a, 0x0f, 0x0e, 0, 0]));
        Rtl8139Controller.Realize(_device);
        Array.Clear(Registers);
        "GAPSPCI_BRIDGE_2\0"u8.CopyTo(Registers);
        "SEGA"u8.CopyTo(Registers.AsSpan(0x1c));
        ClearReceive();
        _rxSchedulerId = Sh4DreamcastRuntime.Scheduler.Register(0, DeliverReceive);
        Sh4DreamcastRuntime.Scheduler.Request(_rxSchedulerId, RxPollCycles);
    }

    internal static partial void Term()
    {
        try
        {
            if (_device is { } device)
            {
                try
                {
                    ModemBbaPort.Transport?.Stop();
                }
                finally
                {
                    try
                    {
                        Rtl8139Controller.Destroy(device);
                    }
                    finally
                    {
                        _device = null;
                    }
                }
            }
        }
        finally
        {
            try
            {
                if (_rxSchedulerId != -1)
                {
                    Sh4DreamcastRuntime.Scheduler.Unregister(_rxSchedulerId);
                    _rxSchedulerId = -1;
                }
            }
            finally
            {
                ClearReceive();
            }
        }
    }

    internal static partial void Reset(bool hard)
    {
        if (hard)
        {
            Term();
            var platform = Sh4DreamcastRuntime.Platform;
            if (Sh4Configuration.EmulateBba && (platform.IsConsole || platform.IsAtomiswave))
                Init();
        }
    }

    internal static partial uint ReadMem(uint address, uint size)
    {
        Span<byte> bytes = stackalloc byte[sizeof(uint)];
        bytes.Clear();
        if ((address & GapsRamBaseMask) == GapsRamBase)
        {
            if ((address & 0x8000) != 0)
                address += _dmaOffset;
            address &= GapsRamMask;
            if (address + size > GapsRamSize)
            {
                int first = GapsRamSize - (int)address;
                Ram.AsSpan((int)address, first).CopyTo(bytes);
                Ram.AsSpan(0, (int)size - first).CopyTo(bytes[first..]);
            }
            else
                Ram.AsSpan((int)address, (int)size).CopyTo(bytes);
            return BinaryPrimitives.ReadUInt32LittleEndian(bytes);
        }

        Debug.WriteLine($"bba_ReadMem<{size}> {address:x6}");
        switch (address & 0xffff00)
        {
            case GapsBridge:
            case GapsBridge + 0x100:
                address &= GapsBridgeSize - 1;
                Registers.AsSpan((int)address, (int)size).CopyTo(bytes);
                uint data = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
                return address == GapsReset ? data & 0xff : data;
            case GapsPciConfig:
                uint configAddress = address & (GapsPciConfigSize - 1);
                _device!.Pci.Config.AsSpan((int)configAddress, (int)size).CopyTo(bytes);
                uint config = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
                Debug.WriteLine($"pcidev->config(r{size}) {configAddress:x2} {config:x}");
                return config;
            case GapsRtlRegisters:
                return (uint)Rtl8139Controller.ReadPort(_device!, address & (GapsRtlRegistersSize - 1), size);
            default:
                Trace.TraceInformation($"bba_ReadMem<{size}> address {address:x} unknown");
                return uint.MaxValue;
        }
    }

    internal static partial void WriteMem(uint address, uint data, uint size)
    {
        Span<byte> bytes = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, data);
        if ((address & GapsRamBaseMask) == GapsRamBase)
        {
            if ((address & 0x8000) != 0)
                address += _dmaOffset;
            address &= GapsRamMask;
            if (address + size > GapsRamSize)
            {
                int first = GapsRamSize - (int)address;
                bytes[..first].CopyTo(Ram.AsSpan((int)address));
                bytes.Slice(first, (int)size - first).CopyTo(Ram);
            }
            else
                bytes[..(int)size].CopyTo(Ram.AsSpan((int)address));
            return;
        }

        Debug.WriteLine($"bba_WriteMem<{size}> {address:x6} = {data:x}");
        switch (address & 0xffff00)
        {
            case GapsBridge:
            case GapsBridge + 0x100:
                address &= GapsBridgeSize - 1;
                bytes[..(int)size].CopyTo(Registers.AsSpan((int)address));
                switch (address)
                {
                    case GapsInterruptEnable:
                        SetInterrupt();
                        break;
                    case GapsReset:
                        if ((data & 1) != 0)
                        {
                            Trace.TraceInformation("BBA: GAPS reset");
                            Rtl8139Controller.Reset(_device!);
                            ModemBbaPort.Transport?.Stop();
                        }
                        break;
                    case GapsDmaOffset:
                        _dmaOffset = data & GapsRamMask;
                        break;
                }
                break;
            case GapsPciConfig:
                Debug.WriteLine($"pcidev->config(w{size}) {address & (GapsPciConfigSize - 1):x2} {data:x}");
                break;
            case GapsRtlRegisters:
                Rtl8139Controller.WritePort(_device!, address & (GapsRtlRegistersSize - 1), data, size);
                break;
            default:
                Trace.TraceInformation($"bba_WriteMem<{size}> address {address:x} unknown (data {data:x})");
                break;
        }
    }

    internal static nint SendPacket(Rtl8139State state, ReadOnlySpan<byte> packet)
    {
        ModemBbaPort.Transport?.ReceiveEthernetFrame(packet);
        return packet.Length;
    }

    internal static partial int ReceiveFrame(ReadOnlySpan<byte> packet)
    {
        if (packet.Length < 6 || packet.Length > MaxEthernetFrameSize)
            return 0;
        lock (RxLock)
        {
            if (RxQueue.Count >= RxQueueMax)
                return 0;
            RxQueue.Enqueue(packet.ToArray());
            Volatile.Write(ref _rxPending, true);
        }
        return 1;
    }

    internal static void ReadPciDma(Rtl8139PciDevice device, ulong address, Span<byte> destination) =>
        Ram.AsSpan((int)(address & GapsRamMask), destination.Length).CopyTo(destination);

    internal static void WritePciDma(Rtl8139PciDevice device, ulong address, ReadOnlySpan<byte> source) =>
        source.CopyTo(Ram.AsSpan((int)(address & GapsRamMask), source.Length));

    internal static partial void Serialize(BinaryWriter writer)
    {
        if (_device is null)
            return;
        writer.Write(Registers);
        writer.Write(Ram);
        writer.Write(_dmaOffset);
        writer.Write(_interruptPending);
        Rtl8139Controller.Serialize(_device, writer);
    }

    internal static partial void Deserialize(BinaryReader reader, int version)
    {
        if (_device is null)
            return;
        reader.BaseStream.ReadExactly(Registers);
        reader.BaseStream.ReadExactly(Ram);
        _dmaOffset = reader.ReadUInt32();
        _interruptPending = reader.ReadBoolean();
        if (Rtl8139Controller.Deserialize(_device, reader, version))
            ModemBbaPort.Transport?.Start();
    }

    internal static uint NetCrc32(ReadOnlySpan<byte> packet)
    {
        uint crc = uint.MaxValue;
        foreach (byte value in packet)
        {
            byte current = value;
            for (int bit = 0; bit < 8; bit++)
            {
                uint carry = (crc >> 31) ^ (uint)(current & 1);
                crc <<= 1;
                current >>= 1;
                if (carry != 0)
                    crc = (crc ^ 0x04c11db6) | carry;
            }
        }
        return crc;
    }

    private static bool IsPowerOfTwo(ulong value)
    {
        if (value == 0)
            return false;
        return (value & (value - 1)) == 0;
    }

    internal static int GetPciBar(Rtl8139PciDevice device, int region)
    {
        if (region != Rtl8139PciDevice.RomSlot)
            return Rtl8139PciDevice.BaseAddress0 + region * 4;

        int type = device.Config[Rtl8139PciDevice.HeaderType] & ~Rtl8139PciDevice.HeaderTypeMultiFunction;
        return type == Rtl8139PciDevice.HeaderTypeBridge ? Rtl8139PciDevice.RomAddress1 : Rtl8139PciDevice.RomAddress;
    }

    internal static void RegisterPciBar(Rtl8139PciDevice device, int region, byte type, Rtl8139MemoryRegion memory)
    {
        ulong size = memory.Size;
        Sh4HostRuntime.Verify(region >= 0);
        Sh4HostRuntime.Verify(region < Rtl8139PciDevice.RegionCount);
        Sh4HostRuntime.Verify(IsPowerOfTwo(size));

        ref Rtl8139PciRegion entry = ref device.Regions[region];
        entry.Address = ulong.MaxValue;
        entry.Size = size;
        entry.Type = type;

        ulong writeMask = ~(size - 1);
        if (region == Rtl8139PciDevice.RomSlot)
            writeMask |= Rtl8139PciDevice.RomAddressEnable;

        int address = GetPciBar(device, region);
        Rtl8139PciDevice.SetLong(device.Config.AsSpan(address), type);
        Rtl8139PciDevice.SetLong(device.WriteMask.AsSpan(address), (uint)(writeMask & 0xffffffff));
        Rtl8139PciDevice.SetLong(device.CheckMask.AsSpan(address), uint.MaxValue);
    }
}
