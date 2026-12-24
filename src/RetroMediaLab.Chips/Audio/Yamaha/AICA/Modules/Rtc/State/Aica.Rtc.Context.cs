using System.IO;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Rtc;

internal sealed unsafe partial class AicaRtc
{
    internal void Serialize(BinaryWriter writer)
    {
        writer.Write(_writeEnable);
        writer.Write(_realTimeClock);
    }

    internal void Deserialize(BinaryReader reader)
    {
        uint rtcEnabled = reader.ReadUInt32();
        uint realTimeClock = reader.ReadUInt32();
        if ((rtcEnabled & ~RtcWriteEnableMask) != 0)
            throw new InvalidDataException();
        _writeEnable = rtcEnabled;
        _realTimeClock = realTimeClock;
    }
}
