using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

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
