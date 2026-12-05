using System.IO;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaRtc
{
    internal static void Serialize(BinaryWriter writer)
    {
        writer.Write(_rtcEnabled);
        writer.Write(_realTimeClock);
    }

    internal static void Deserialize(BinaryReader reader)
    {
        _rtcEnabled = reader.ReadUInt32();
        _realTimeClock = reader.ReadUInt32();
    }
}
