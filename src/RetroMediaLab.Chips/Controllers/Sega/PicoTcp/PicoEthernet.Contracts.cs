namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

#if PICO_SUPPORT_ETH
internal unsafe interface IPicoEthernetStack
{
#if PICO_SUPPORT_IPV4
    PicoProtocol Ipv4 { get; }
    bool IsIpv4Broadcast(uint address);
    bool IsIpv4Multicast(uint address);
    int ArpReceive(PicoFrame* frame);
    PicoEth* ArpGet(PicoFrame* frame);
    void ArpPostpone(PicoFrame* frame);
    void Icmp4ParameterProblem(PicoFrame* frame, ushort offset);
#endif
#if PICO_SUPPORT_IPV6
    PicoProtocol Ipv6 { get; }
    bool IsIpv6Multicast(byte* address);
    PicoEth* Ipv6GetNeighbor(PicoFrame* frame);
    void Ipv6Postpone(PicoFrame* frame);
#endif
    uint DeviceOverhead(void* device);
    PicoEth* DeviceMac(void* device);
    int DeviceBroadcast(PicoFrame* frame);
    int SendToDevice(PicoFrame* frame);
    void SetError(PicoError error);
}

internal sealed partial class PicoEthernet
{
    internal PicoProtocol Protocol { get; }
}
#endif
