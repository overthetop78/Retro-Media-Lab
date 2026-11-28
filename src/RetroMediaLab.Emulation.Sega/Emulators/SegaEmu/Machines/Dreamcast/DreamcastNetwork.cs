using System.IO;
using RetroMediaLab.Chips.Controllers.Sega.Modem;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastNetwork
{
    public static void SetBroadbandAdapterEnabled(bool enabled) => ModemBbaPort.BroadbandAdapterEnabled = enabled;
    public static void SetDcNetEnabled(bool enabled) => ModemBbaNetwork.UseDcNet = enabled;

    public static void ConfigureDcNet(Action<bool> setNetworkState, Func<string> readServer)
    {
        ModemBbaNetwork.Configure(() => new DcNetService(setNetworkState, readServer()),
            () => ModemBbaPort.CreatePicoTcp(setNetworkState, static () => ModemBbaNetwork.GameId)
                ?? throw new InvalidOperationException("PicoTCP is not available in this build."));
        ModemBbaPort.BindTransport(new Transport());
    }

    public static void Release()
    {
        try { ModemBbaNetwork.Configure(null, null); }
        finally { ModemBbaPort.BindTransport(null); }
    }

    public static void ResetBroadbandAdapter(bool hard) => ModemBbaPort.ResetBroadbandAdapter(hard);
    public static void SerializeBroadbandAdapter(BinaryWriter writer) => ModemBbaPort.SerializeBroadbandAdapter(writer);
    public static void DeserializeBroadbandAdapter(BinaryReader reader, int version) => ModemBbaPort.DeserializeBroadbandAdapter(reader, version);
    public static void SerializeModem(BinaryWriter writer) => ModemBbaPort.SerializeModem(writer);
    public static void DeserializeModem(BinaryReader reader, int version) => ModemBbaPort.DeserializeModem(reader, version);

    private sealed class Transport : IModemBbaNetworkService
    {
        public bool Start() => ModemBbaNetwork.Start();
        public void Stop() => ModemBbaNetwork.Stop();
        public void WriteModem(byte value) => ModemBbaNetwork.WriteModem(value);
        public int ReadModem() => ModemBbaNetwork.ReadModem();
        public int ModemAvailable() => ModemBbaNetwork.ModemAvailable();
        public void ReceiveEthernetFrame(ReadOnlySpan<byte> frame) => ModemBbaNetwork.ReceiveEthernetFrame(frame);
        public void Dispose() => Release();
    }
}
