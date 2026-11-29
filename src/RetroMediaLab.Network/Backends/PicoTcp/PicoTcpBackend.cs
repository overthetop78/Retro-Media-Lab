using System.Net;
using RetroMediaLab.Network.Interfaces;

namespace RetroMediaLab.Network.Backends.PicoTcp;

public static class PicoTcpBackend
{
    public static INetworkSession? Create(Action<bool> setNetworkState, Func<string> gameId,
        Func<bool> useEthernet, IPAddress? localAddress, EthernetFrameOutput sendEthernet)
    {
#if PICO_SUPPORT_ETH && PICO_SUPPORT_IPV4 && PICO_SUPPORT_TCP && !PICO_SUPPORT_IPV6 && !PICO_SUPPORT_DNS_CLIENT
        return PicoTcpService.Create(setNetworkState, gameId, useEthernet, localAddress, sendEthernet);
#else
        return null;
#endif
    }
}
