using RetroMediaLab.Chips.Controllers.Sega.Modem;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal sealed partial class PicoTcpService : IModemBbaNetworkService
{
    public partial bool Start();
    public partial void Stop();
    public partial void WriteModem(byte value);
    public partial int ReadModem();
    public partial int ModemAvailable();
    public partial void ReceiveEthernetFrame(ReadOnlySpan<byte> frame);
}
