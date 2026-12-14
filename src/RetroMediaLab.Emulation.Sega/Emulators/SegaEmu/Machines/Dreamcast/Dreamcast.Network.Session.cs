using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastNetworkSession
{
    private static INetworkSession? _service;
    private static Func<INetworkSession>? _createDcNet;
    private static Func<INetworkSession>? _createPicoTcp;
    private static bool _usingDcNet;

    internal static string GameId => DreamcastSettings.Content.GameId;
    internal static bool UseDcNet { get; set; } = true;

    internal static void Configure(Func<INetworkSession>? createDcNet, Func<INetworkSession>? createPicoTcp)
    {
        ReleaseService();
        _createDcNet = createDcNet;
        _createPicoTcp = createPicoTcp;
    }

    internal static bool Start()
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

    internal static void Stop() => _service?.Stop();

    internal static void WriteModem(byte value)
    {
        Sh4Machine.Verify(_service is not null);
        _service!.WriteModem(value);
    }

    internal static int ReadModem()
    {
        Sh4Machine.Verify(_service is not null);
        return _service!.ReadModem();
    }

    internal static int ModemAvailable()
    {
        Sh4Machine.Verify(_service is not null);
        return _service!.ModemAvailable();
    }

    internal static void ReceiveEthernetFrame(ReadOnlySpan<byte> frame)
    {
        Start();
        _service!.ReceiveEthernetFrame(frame);
    }

    private static void ReleaseService()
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

