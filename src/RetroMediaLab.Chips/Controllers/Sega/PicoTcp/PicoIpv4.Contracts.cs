using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal static class PicoIpv4Constants
{
    internal const uint Any = PicoConstants.Ipv4Any;
    internal const uint Mtu = 1500;
    internal static unsafe uint HeaderSize => (uint)sizeof(PicoIpv4Header);
    internal static uint MaxPayload => Mtu - HeaderSize;
    internal const ushort DontFragment = 0x4000;
    internal const ushort MoreFragments = 0x2000;
    internal const ushort Evil = 0x8000;
    internal const ushort FragmentMask = 0x1fff;
    internal const byte DefaultTtl = 64;
#if MBED
    internal const uint MaxFragmentedSize = PicoSocketConstants.DefaultQueue;
#else
    internal const uint MaxFragmentedSize = 63 * 1024;
#endif
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct PicoIpv4Header
{
    internal byte VersionHeaderLength;
    internal byte TypeOfService;
    internal ushort Length;
    internal ushort Id;
    internal ushort Fragment;
    internal byte TimeToLive;
    internal byte Protocol;
    internal ushort Checksum;
    internal PicoIp4 Source;
    internal PicoIp4 Destination;

    internal static unsafe byte* Options(PicoIpv4Header* header) => (byte*)(header + 1);
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct PicoIpv4PseudoHeader
{
    internal PicoIp4 Source;
    internal PicoIp4 Destination;
    internal byte Zeros;
    internal byte Protocol;
    internal ushort Length;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct PicoIpv4Link
{
    internal void* Device;
    internal PicoIp4 Address;
    internal PicoIp4 Netmask;
#if PICO_SUPPORT_MCAST
    internal void* MulticastGroups;
    internal byte MulticastCompatibility;
    internal byte MulticastLastQueryInterval;
#endif
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct PicoIpv4Route
{
    internal PicoIp4 Destination;
    internal PicoIp4 Netmask;
    internal PicoIp4 Gateway;
    internal PicoIpv4Link* Link;
    internal uint Metric;
}

internal unsafe interface IPicoIpv4Protocol
{
    PicoProtocol Protocol { get; }
    PicoTree Routes { get; }

    int Compare(PicoIp4* left, PicoIp4* right);
    int ToString(byte* buffer, uint address);
    int FromString(byte* text, uint* address);
    int IsValidNetmask(uint mask);
    int IsUnicast(uint address);
    int IsMulticast(uint address);
    int IsBroadcast(uint address);
    int IsLoopback(uint address);
    int IsValidSource(uint address, PicoDevice device);

    int AddLink(PicoDevice device, PicoIp4 address, PicoIp4 netmask);
    int DeleteLink(PicoDevice device, PicoIp4 address);
    int Rebound(PicoFrame* frame);

    int PushFrame(PicoFrame* frame, PicoIp4* destination, byte protocol);
    PicoIpv4Link* GetLink(PicoIp4* address);
    PicoIpv4Link* GetLinkByDevice(PicoDevice device);
    PicoIpv4Link* GetNextLinkByDevice(PicoDevice device, PicoIpv4Link* last);
    PicoDevice? FindLinkDevice(PicoIp4* address);
    PicoIp4* FindSource(PicoIp4* destination);
    PicoDevice? FindSourceDevice(PicoIp4* destination);
    int AddRoute(PicoIp4 address, PicoIp4 netmask, PicoIp4 gateway, int metric, PicoIpv4Link* link);
    int DeleteRoute(PicoIp4 address, PicoIp4 netmask, int metric);
    PicoIp4 GetRouteGateway(PicoIp4* address);
    void SetBroadcastLink(PicoIpv4Link* link);
    void Unreachable(PicoFrame* frame, int error);

    int JoinMulticast(PicoIp4* link, PicoIp4* group, byte referenceCount, byte filterMode, PicoTree? filter);
    int LeaveMulticast(PicoIp4* link, PicoIp4* group, byte referenceCount, byte filterMode, PicoTree? filter);
    PicoIpv4Link* GetDefaultMulticastLink();
    int CleanupLinks(PicoDevice device);
}
