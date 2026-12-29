using System.IO;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Rtc;

internal sealed unsafe partial class AicaRtc
{
    internal void Serialize(BinaryWriter writer, bool includeClock = true)
    {
        writer.Write(_writeEnable);
        // Conserve les octets réservés du format historique, sans y enregistrer l’heure.
        writer.Write(includeClock ? _realTimeClock : 0u);
    }

    internal void Deserialize(BinaryReader reader, bool restoreClock = true)
    {
        uint rtcEnabled = reader.ReadUInt32();
        uint realTimeClock = reader.ReadUInt32();
        if ((rtcEnabled & ~RtcWriteEnableMask) != 0)
            throw new InvalidDataException();
        _writeEnable = rtcEnabled;
        if (restoreClock) _realTimeClock = realTimeClock;
    }
}
