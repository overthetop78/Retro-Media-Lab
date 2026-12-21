using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastNetworkSession
{
    private readonly DreamcastSettings _settings;
    internal DreamcastNetworkSession(DreamcastSettings settings) => _settings = settings;
    private INetworkSession? _service;
    private Func<INetworkSession>? _createDcNet;
    private Func<INetworkSession>? _createPicoTcp;
    private bool _usingDcNet;

    internal string GameId => _settings.Content.GameId;
    internal bool UseDcNet { get; set; } = true;

    internal void Configure(Func<INetworkSession>? createDcNet, Func<INetworkSession>? createPicoTcp)
    {
        ReleaseService();
        _createDcNet = createDcNet;
        _createPicoTcp = createPicoTcp;
    }

    internal bool Start()
    {
        bool useDcNet = UseDcNet;
        if (_service is null || _usingDcNet != useDcNet)
        {
            ReleaseService();
            Func<INetworkSession> create = (useDcNet ? _createDcNet : _createPicoTcp)
                ?? throw new InvalidOperationException(DreamcastNetworkDiagnostics.StartMessage39);
            _service = create();
            _usingDcNet = useDcNet;
        }
        return _service.Start();
    }

    internal void Stop() => _service?.Stop();

    internal void WriteModem(byte value)
    {
        Sh4Machine.Verify(_service is not null);
        _service!.WriteModem(value);
    }

    internal int ReadModem()
    {
        Sh4Machine.Verify(_service is not null);
        return _service!.ReadModem();
    }

    internal int ModemAvailable()
    {
        Sh4Machine.Verify(_service is not null);
        return _service!.ModemAvailable();
    }

    internal void ReceiveEthernetFrame(ReadOnlySpan<byte> frame)
    {
        Start();
        _service!.ReceiveEthernetFrame(frame);
    }

    private void ReleaseService()
    {
        INetworkSession? service = _service;
        _service = null;
        if (service is null)
            return;
        try
        {
            service.Stop();
        }
        finally
        {
            service.Dispose();
        }
    }
}

