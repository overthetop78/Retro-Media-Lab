using RetroMediaLab.Chips.Dreamcast;

namespace RetroMediaLab.Chips.Controllers.Sega;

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
            _service = (useDcNet ? _createDcNet : _createPicoTcp)?.Invoke();
            _usingDcNet = useDcNet;
        }
        return _service?.Start() ?? false;
    }

    internal static partial void Stop() => _service?.Stop();

    internal static partial void WriteModem(byte value) => _service?.WriteModem(value);

    internal static partial int ReadModem() => _service?.ReadModem() ?? -1;

    internal static partial int ModemAvailable() => _service?.ModemAvailable() ?? 0;

    internal static partial void ReceiveEthernetFrame(ReadOnlySpan<byte> frame)
    {
        Start();
        _service?.ReceiveEthernetFrame(frame);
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
