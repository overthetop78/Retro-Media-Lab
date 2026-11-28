using System.IO;
using RetroMediaLab.Chips.Controllers.Sega.Bba;
using RetroMediaLab.Chips.Controllers.Sega.Modem;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Controllers.Sega;

public static class DreamcastNetwork
{
    public static void SetBroadbandAdapterEnabled(bool enabled) => Sh4Configuration.EmulateBba = enabled;
    public static void SetDcNetEnabled(bool enabled) => ModemBbaNetwork.UseDcNet = enabled;

    public static void ConfigureDcNet(Action<bool> setNetworkState, Func<string> readServer) =>
        ModemBbaNetwork.Configure(() => new DcNetService(setNetworkState, readServer()), null);

    public static void Release() => ModemBbaNetwork.Configure(null, null);

    public static void ResetBroadbandAdapter(bool hard) => BroadbandAdapter.Reset(hard);
    public static void SerializeBroadbandAdapter(BinaryWriter writer) => BroadbandAdapter.Serialize(writer);
    public static void DeserializeBroadbandAdapter(BinaryReader reader, int version) => BroadbandAdapter.Deserialize(reader, version);
    public static void SerializeModem(BinaryWriter writer) => DreamcastModem.Serialize(writer);
    public static void DeserializeModem(BinaryReader reader, int version) => DreamcastModem.Deserialize(reader, version);
}
