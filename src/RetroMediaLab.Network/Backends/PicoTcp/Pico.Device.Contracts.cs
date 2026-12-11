using System.Runtime.InteropServices;

namespace RetroMediaLab.Network.Backends.PicoTcp;

[StructLayout(LayoutKind.Sequential)]
internal struct PicoEthernetDevice
{
    internal PicoEth Mac;
}

#if PICO_SUPPORT_IPV6
internal struct PicoNeighborHostVariables
{
    internal byte Routing;
    internal byte HopLimit;
    internal ulong BaseTime;
    internal ulong ReachableTime;
    internal ulong RetransmitTime;
#if PICO_SUPPORT_6LOWPAN
    internal byte LowpanFlags;
#endif
}
#endif

internal unsafe delegate int PicoDeviceSend(PicoDevice device, void* buffer, int length);

internal unsafe class PicoDevice
{
    internal const int MaxNameLength = 16;

    internal readonly byte[] Name = new byte[MaxNameLength];
    internal uint Hash;
    internal uint Overhead;
    internal uint Mtu;
    internal PicoEthernetDevice* Ethernet;
    internal PicoLinkLayerMode Mode { get; set; }
    internal PicoQueue? Input;
    internal PicoQueue? Output;
    internal Func<PicoDevice, int>? LinkState;
    internal PicoDeviceSend? Send;
    internal Func<PicoDevice, int, int>? Poll;
    internal Action<PicoDevice>? Destroy { get; set; }
    internal Func<PicoDevice, int, int>? DeferredInterrupt { get; set; }
    internal int ServingInterrupt { get; set; }
#if PICO_SUPPORT_IPV6
    internal PicoNeighborHostVariables HostVariables;
#endif
    internal int Proxied;

    internal GCHandle Handle;
    internal void* Identity => (void*)GCHandle.ToIntPtr(Handle);

    internal static PicoDevice FromIdentity(void* identity) =>
        (PicoDevice)GCHandle.FromIntPtr((nint)identity).Target!;
}

internal unsafe interface IPicoDeviceStack
{
    void SetError(PicoError error);
    void ReceiveDatalink(PicoFrame* frame);
#if PICO_SUPPORT_IPV4
    void CleanupIpv4Links(PicoDevice device);
#endif
#if PICO_SUPPORT_IPV6
    void CleanupIpv6Links(PicoDevice device);
    uint Random();
    void FeedRandom(uint value);
    object? FindIpv6Link(PicoIp6 address);
    object? AddIpv6Link(PicoDevice device, PicoIp6 address, PicoIp6 netmask);
    void SolicitRouter(PicoDevice device, PicoIp6 address);
#if PICO_SUPPORT_6LOWPAN
    object? AddIpv6LinkWithoutDad(PicoDevice device, PicoIp6 address, PicoIp6 netmask);
    bool IsIpv6LinkLocal(PicoIp6 address);
    void StartLowpanSolicitation(object link);
    void RegisterLowpanLink(object link);
    int SendLowpan(PicoDevice device, PicoFrame* frame);
#endif
#endif
}

internal sealed unsafe partial class PicoDeviceRegistry
{
    internal PicoTree Devices { get; }

    internal partial int Initialize(PicoDevice device, ReadOnlySpan<byte> name, byte* mac);
    internal partial void Destroy(PicoDevice device);
    internal partial int Loop(int score, int direction);
    internal partial PicoDevice? GetDevice(ReadOnlySpan<byte> name);
    internal partial int Broadcast(PicoFrame* frame);
    internal static partial int GetLinkState(PicoDevice device);
    internal partial int InitializeRandomIpv6LinkLocal(PicoDevice device);
#if PICO_SUPPORT_IPV6
    internal partial object? AddLocalIpv6Link(PicoDevice device, PicoIp6 prefix);
#endif
}
