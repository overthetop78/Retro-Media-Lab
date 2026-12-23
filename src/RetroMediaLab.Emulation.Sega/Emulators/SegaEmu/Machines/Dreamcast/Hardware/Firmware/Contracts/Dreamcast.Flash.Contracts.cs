using System.Runtime.InteropServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct DreamcastFlashSystemConfiguration
{
    internal ushort BlockId;
    internal ushort TimeLow;
    internal ushort TimeHigh;
    internal sbyte TimeZone;
    internal byte Language;
    internal byte Mono;
    internal byte AutoStart;
    internal fixed byte Unknown2[4];
    internal fixed byte Reserved[50];
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct DreamcastFlashIsp1Block
{
    internal ushort BlockId;
    internal fixed byte Unknown[4];
    internal fixed byte Sega[4];
    internal fixed byte Username[28];
    internal fixed byte Password[16];
    internal fixed byte Phone[8];
    internal ushort Crc;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct DreamcastFlashIsp2Block
{
    internal ushort BlockId;
    internal fixed byte Sega[4];
    internal fixed byte Username[28];
    internal fixed byte Password[16];
    internal fixed byte Phone[12];
    internal ushort Crc;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal unsafe partial struct DreamcastFlashBbaBlock
{
    internal ushort BlockId;
    internal fixed byte Sega[4];
    internal byte Method;
    internal fixed byte Reserved[3];
    internal uint IpAddress;
    internal uint Netmask;
    internal uint Broadcast;
    internal uint Dns1;
    internal uint Dns2;
    internal uint Gateway;
    internal fixed byte Unknown2[28];
    internal ushort Crc;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct DreamcastFlashHeaderBlock
{
    internal fixed byte Magic[16];
    internal byte PartitionId;
    internal byte Version;
    internal fixed byte Reserved[46];
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct DreamcastFlashUserBlock
{
    internal ushort BlockId;
    internal fixed byte Data[60];
    internal ushort Crc;
}
