using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Network.Rockwell.R6785;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Modem;
internal sealed partial class DreamcastModem
{
    private sealed class NetworkInput(IDreamcastModemHost host) : IModemInStream
    {
        public int Read() => host.NetworkSession?.ReadModem() ?? -1;
        public int Available() => host.NetworkSession?.ModemAvailable() ?? 0;
    }

    private sealed class NetworkOutput(IDreamcastModemHost host) : IModemOutStream
    {
        public void Write(byte value) => host.NetworkSession?.WriteModem(value);
    }

    private bool _transportStarted;
    public void SetLineState(bool connected)
    {
        _transportStarted = connected;
        if (connected)
            _host.NetworkSession?.Start();
        else
            _host.NetworkSession?.Stop();
    }

    public void SetInterrupt(bool asserted) => _bridge.SetModemInterrupt(asserted);
    public bool TryGetConnectionConfiguration(out byte configuration)
    {
        configuration = CompatibilityConfiguration;
        return _host.GameId is First33600Game or Second33600Game;
    }

    public void ReportUnsupportedDspAccess(int address, int width) => _host.ReportUnsupportedDspAccess(address, width);
}
