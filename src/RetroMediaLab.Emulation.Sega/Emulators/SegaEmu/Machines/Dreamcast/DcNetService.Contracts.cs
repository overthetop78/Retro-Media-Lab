using RetroMediaLab.Chips.Controllers.Sega.Modem;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DcNetService : IModemBbaNetworkService
{
    public partial bool Start();
    public partial void Stop();
    public partial void WriteModem(byte value);
    public partial int ReadModem();
    public partial int ModemAvailable();
    public partial void ReceiveEthernetFrame(ReadOnlySpan<byte> frame);
}
