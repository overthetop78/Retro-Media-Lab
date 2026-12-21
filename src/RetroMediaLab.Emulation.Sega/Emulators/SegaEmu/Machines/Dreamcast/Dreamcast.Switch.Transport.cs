using System.Net.NetworkInformation;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;
using RetroMediaLab.Network;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastSwitchTransport(EthernetSwitch ethernetSwitch, PhysicalAddress address, Action<bool> setNetworkState, DreamcastNetwork network)
    : INetworkSession
{
    private const int ReceiveBatchSize = 32;
    private const int MinimumFrameLength = 14;
    private const int MaximumBbaFrameLength = 1514;
    private EthernetSwitch.Port? _port;

    public bool Start()
    {
        if (_port is null)
        {
            _port = ethernetSwitch.Connect(address);
            setNetworkState(true);
        }
        return true;
    }

    public void Stop()
    {
        if (_port is not { } port)
            return;
        _port = null;
        try { port.Dispose(); }
        finally { setNetworkState(false); }
    }

    public void ReceiveEthernetFrame(ReadOnlySpan<byte> frame)
    {
        if (frame.Length is < MinimumFrameLength or > MaximumBbaFrameLength)
            return;
        Start();
        _port!.Send(frame);
    }

    internal void Poll()
    {
        if (_port is not { } port)
            return;
        for (int i = 0; i < ReceiveBatchSize && port.TryReceive(out var frame); i++)
            network.ReceiveBroadbandFrame(frame.Span);
    }

    public void WriteModem(byte value) { }
    public int ReadModem() => -1;
    public int ModemAvailable() => 0;
    public void Dispose() => Stop();
}
