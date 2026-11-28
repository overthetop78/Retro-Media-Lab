using System.IO;
using RetroMediaLab.Chips.Controllers.Sega.Bba;
using RetroMediaLab.Chips.Controllers.Sega.PicoTcp;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Controllers.Sega.Modem;

public interface IModemBbaNetworkService : IDisposable
{
    bool Start();
    void Stop();
    void WriteModem(byte value);
    int ReadModem();
    int ModemAvailable();
    void ReceiveEthernetFrame(ReadOnlySpan<byte> frame);
}

public static class ModemBbaPort
{
    internal static IModemBbaNetworkService? Transport { get; private set; }

    public static void BindTransport(IModemBbaNetworkService? transport) => Transport = transport;
    public static bool BroadbandAdapterEnabled
    {
        get => Sh4Configuration.EmulateBba;
        set => Sh4Configuration.EmulateBba = value;
    }

    public static IModemBbaNetworkService? CreatePicoTcp(Action<bool> setNetworkState, Func<string> gameId)
    {
#if PICO_SUPPORT_ETH && PICO_SUPPORT_IPV4 && PICO_SUPPORT_TCP && !PICO_SUPPORT_IPV6 && !PICO_SUPPORT_DNS_CLIENT
        return PicoTcpService.Create(setNetworkState, gameId, static () => BroadbandAdapterEnabled);
#else
        return null;
#endif
    }

    public static void ReceiveBroadbandFrame(ReadOnlySpan<byte> frame) => BroadbandAdapter.ReceiveFrame(frame);
    public static void ResetBroadbandAdapter(bool hard) => BroadbandAdapter.Reset(hard);
    public static void SerializeBroadbandAdapter(BinaryWriter writer) => BroadbandAdapter.Serialize(writer);
    public static void DeserializeBroadbandAdapter(BinaryReader reader, int version) => BroadbandAdapter.Deserialize(reader, version);
    public static void SerializeModem(BinaryWriter writer) => DreamcastModem.Serialize(writer);
    public static void DeserializeModem(BinaryReader reader, int version) => DreamcastModem.Deserialize(reader, version);
}
