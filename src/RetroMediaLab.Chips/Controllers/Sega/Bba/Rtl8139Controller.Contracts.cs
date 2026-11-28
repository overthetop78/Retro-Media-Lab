using System.Buffers.Binary;
using System.IO;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.Bba;

internal readonly record struct Rtl8139NicConfig(byte[] MacAddress);

internal sealed class Rtl8139NetClientState
{
    internal int LinkDown;
}

internal struct Rtl8139MemoryRegion
{
    internal uint Size;
}

[StructLayout(LayoutKind.Sequential, Size = 24)]
internal struct Rtl8139PciRegion
{
    internal ulong Address;
    internal ulong Size;
    internal byte Type;
}

internal sealed class Rtl8139PciDevice
{
    internal const int RomSlot = 6;
    internal const int RegionCount = 7;
    internal const ushort VendorRealtek = 0x10ec;
    internal const ushort DeviceRealtek8139 = 0x8139;
    internal const int HeaderType = 0x0e;
    internal const int HeaderTypeBridge = 1;
    internal const int HeaderTypeMultiFunction = 0x80;
    internal const int BaseAddress0 = 0x10;
    internal const byte BaseAddressSpaceIo = 0x01;
    internal const byte BaseAddressSpaceMemory = 0x00;
    internal const byte BaseAddressMemoryType64 = 0x04;
    internal const int RomAddress = 0x30;
    internal const ulong RomAddressEnable = 0x01;
    internal const int CapabilityList = 0x34;
    internal const int InterruptPin = 0x3d;
    internal const int RomAddress1 = 0x38;

    internal readonly byte[] Config = new byte[256];
    internal readonly byte[] CheckMask = new byte[256];
    internal readonly byte[] WriteMask = new byte[256];
    internal readonly Rtl8139PciRegion[] Regions = new Rtl8139PciRegion[RegionCount];

    internal static ushort GetWord(ReadOnlySpan<byte> config) =>
        BinaryPrimitives.ReadUInt16LittleEndian(config);

    internal static void SetLong(Span<byte> config, uint value) =>
        BinaryPrimitives.WriteUInt32LittleEndian(config, value);
}

internal static partial class Rtl8139Controller
{
    internal static partial void Realize(Rtl8139State state);
    internal static partial ulong ReadPort(Rtl8139State state, ulong address, uint size);
    internal static partial void WritePort(Rtl8139State state, ulong address, ulong value, uint size);
    internal static partial void Reset(Rtl8139State state);
    internal static partial bool CanReceive(Rtl8139State state);
    internal static partial nint Receive(Rtl8139State state, ReadOnlySpan<byte> buffer);
    internal static partial Rtl8139State Init(Rtl8139NicConfig config);
    internal static partial void Destroy(Rtl8139State state);
    internal static partial void Serialize(Rtl8139State state, BinaryWriter writer);
    internal static partial bool Deserialize(Rtl8139State? state, BinaryReader reader, int version);
}
