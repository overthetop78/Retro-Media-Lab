using System.IO;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaRtc
{
    internal void Serialize(BinaryWriter writer)
    {
        writer.Write(_rtcEnabled);
        writer.Write(_realTimeClock);
    }

    internal void Deserialize(BinaryReader reader)
    {
        _rtcEnabled = reader.ReadUInt32();
        _realTimeClock = reader.ReadUInt32();
    }
}
