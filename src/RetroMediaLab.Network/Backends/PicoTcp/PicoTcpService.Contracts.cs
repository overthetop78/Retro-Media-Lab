using RetroMediaLab.Network.Interfaces;

namespace RetroMediaLab.Network.Backends.PicoTcp;

internal sealed partial class PicoTcpService : INetworkSession
{
    public partial bool Start();
    public partial void Stop();
    public partial void WriteModem(byte value);
    public partial int ReadModem();
    public partial int ModemAvailable();
    public partial void ReceiveEthernetFrame(ReadOnlySpan<byte> frame);
}
