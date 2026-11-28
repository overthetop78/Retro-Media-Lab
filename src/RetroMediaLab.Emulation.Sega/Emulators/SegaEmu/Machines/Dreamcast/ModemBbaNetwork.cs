using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.Sega.Modem;
using RetroMediaLab.Chips.Dreamcast;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static partial class ModemBbaNetwork
{
    private static IModemBbaNetworkService? _service;
    private static Func<IModemBbaNetworkService>? _createDcNet;
    private static Func<IModemBbaNetworkService>? _createPicoTcp;
    private static bool _usingDcNet;

    internal static string GameId => DreamcastSettings.Content.GameId;
    internal static bool UseDcNet { get; set; } = true;

    internal static void Configure(Func<IModemBbaNetworkService>? createDcNet, Func<IModemBbaNetworkService>? createPicoTcp)
    {
        ReleaseService();
        _createDcNet = createDcNet;
        _createPicoTcp = createPicoTcp;
    }

    internal static partial bool Start()
    {
        bool useDcNet = UseDcNet;
        if (_service is null || _usingDcNet != useDcNet)
        {
            ReleaseService();
            Func<IModemBbaNetworkService> create = (useDcNet ? _createDcNet : _createPicoTcp)
                ?? throw new InvalidOperationException("Dreamcast network service is not configured.");
            _service = create();
            _usingDcNet = useDcNet;
        }
        return _service.Start();
    }

    internal static partial void Stop() => _service?.Stop();

    internal static partial void WriteModem(byte value)
    {
        Sh4Machine.Verify(_service is not null);
        _service!.WriteModem(value);
    }

    internal static partial int ReadModem()
    {
        Sh4Machine.Verify(_service is not null);
        return _service!.ReadModem();
    }

    internal static partial int ModemAvailable()
    {
        Sh4Machine.Verify(_service is not null);
        return _service!.ModemAvailable();
    }

    internal static partial void ReceiveEthernetFrame(ReadOnlySpan<byte> frame)
    {
        Start();
        _service!.ReceiveEthernetFrame(frame);
    }

    private static void ReleaseService()
    {
        IModemBbaNetworkService? service = _service;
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
