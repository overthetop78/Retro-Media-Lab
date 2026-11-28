namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal sealed class PicoDhcpServerSetting
{
    internal uint PoolStart;
    internal uint PoolNext;
    internal uint PoolEnd;
    internal uint LeaseTime;
    internal nuint Device;
    internal nuint Socket;
    internal PicoIp4 ServerIp;
    internal PicoIp4 Netmask;
    internal PicoIp4 DnsServer;
    internal byte Flags;
}

internal readonly record struct PicoDhcpIpv4Link(nuint Device, PicoIp4 Address, PicoIp4 Netmask);

internal interface IPicoDhcpStack
{
    int Error { get; set; }
    PicoDhcpIpv4Link? Ipv4LinkGet(PicoIp4 address);
    nuint Ipv4LinkFind(PicoIp4 address);
    PicoIp4? ArpReverseLookup(ReadOnlySpan<byte> hardwareAddress);
    void ArpCreateEntry(ReadOnlySpan<byte> hardwareAddress, PicoIp4 address, nuint device);
    nuint SocketOpen(byte network, byte transport, Action<ushort, nuint> wakeup);
    int SocketBind(nuint socket, PicoIp4 address, ref ushort port);
    int SocketReceiveFrom(nuint socket, Span<byte> buffer);
    int SocketSendTo(nuint socket, ReadOnlySpan<byte> buffer, PicoIp4 destination, ushort port);
    PicoIp4 SocketLocalAddress(nuint socket);
    void SocketClose(nuint socket);
    void SocketDeleteImmediate(nuint socket);
    int TreeDestroy(PicoTree tree, PicoTreeDeleteKey delete);
}

internal sealed partial class PicoDhcpServer
{
    internal partial int Initiate(PicoDhcpServerSetting? setting);
    internal partial int Destroy(nuint device);
    internal partial void Deinitialize();
}
