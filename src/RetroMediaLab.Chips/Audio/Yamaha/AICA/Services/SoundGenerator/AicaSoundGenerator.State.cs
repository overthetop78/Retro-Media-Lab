using System.IO;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaSoundGenerator
{
    internal static void Serialize(BinaryWriter writer)
    {
        SerializeChannels(writer);
        SerializeTail(writer);
    }

    internal static void SerializeChannels(BinaryWriter writer)
    {
        foreach (Channel channel in Channels)
        {
            writer.Write(channel.Sa);
            writer.Write(channel.Ca);
            writer.Write(channel.StepPosition.Full);
            writer.Write(channel.S0);
            writer.Write(channel.S1);
            writer.Write(channel.Loop.Looped);
            writer.Write(channel.Adpcm.LastQuant);
            writer.Write(channel.Adpcm.LoopStartQuant);
            writer.Write(channel.Adpcm.LoopStartPreviousSample);
            writer.Write(channel.Adpcm.InLoop);
            writer.Write(channel.NoiseState);

            writer.Write(channel.Aeg.Value);
            writer.Write((int)channel.Aeg.State);
            writer.Write(channel.Feg.Value);
            writer.Write((int)channel.Feg.State);
            writer.Write(channel.Feg.Previous1);
            writer.Write(channel.Feg.Previous2);
            writer.Write(channel.Feg.Fraction);

            writer.Write(channel.Lfo.Counter);
            writer.Write(channel.Lfo.State);
            writer.Write(channel.Enabled);
        }
    }

    internal static void SerializeTail(BinaryWriter writer)
    {
        writer.Write((uint)Aica.MidiSendBuffer.Count);
        foreach (byte value in Aica.MidiSendBuffer)
            writer.Write(value);
    }

    internal static void Deserialize(BinaryReader reader, int version)
    {
        DeserializeChannels(reader, version);
        DeserializeTail(reader, version);
    }

    internal static void DeserializeChannels(BinaryReader reader, int version)
    {
        foreach (Channel channel in Channels)
        {
            channel.Quiet = true;
            channel.Feg.CoefficientsValid = false;
            channel.Sa = reader.ReadUInt32();
            channel.Ca = reader.ReadUInt32();
            channel.StepPosition.Full = reader.ReadUInt32();
            channel.UpdatePitch();
            channel.S0 = reader.ReadInt32();
            channel.S1 = reader.ReadInt32();
            channel.Loop.Looped = reader.ReadByte();
            channel.UpdateLoop();
            channel.Adpcm.LastQuant = reader.ReadInt32();
            channel.Adpcm.LoopStartQuant = reader.ReadInt32();
            channel.Adpcm.LoopStartPreviousSample = reader.ReadInt32();
            channel.Adpcm.InLoop = reader.ReadBoolean();
            channel.NoiseState = reader.ReadUInt32();
            channel.UpdateAttenuations();
            channel.UpdateDspMix();

            channel.Aeg.Value = reader.ReadInt32();
            channel.Aeg.State = (EgState)reader.ReadInt32();
            channel.SetAegState(channel.Aeg.State, initialize: false);
            channel.UpdateAeg();
            channel.Feg.Value = reader.ReadUInt32();
            channel.Feg.State = (EgState)reader.ReadInt32();
            channel.Feg.Previous1 = reader.ReadInt32();
            channel.Feg.Previous2 = reader.ReadInt32();
            if (version >= SaveVersion56)
            {
                channel.Feg.Fraction = reader.ReadInt32();
            }
            else
            {
                channel.Feg.Fraction = 0;
                channel.Feg.Previous1 = 0;
                channel.Feg.Previous2 = 0;
            }
            channel.SetFegState(channel.Feg.State, initialize: false);
            channel.UpdateFeg();
            channel.UpdateStreamStep();

            channel.Lfo.Counter = reader.ReadUInt32();
            channel.Lfo.State = reader.ReadByte();
            channel.UpdateLfo(true);
            channel.Enabled = reader.ReadBoolean();
            channel.Quiet = false;
        }
    }

    internal static void DeserializeTail(BinaryReader reader, int version)
    {
        Aica.MidiSendBuffer.Clear();
        if (version >= SaveVersion28)
        {
            uint size = reader.ReadUInt32();
            for (uint index = 0; index < size; index++)
            {
                byte value = reader.ReadByte();
                if (index < Aica.MidiInputFifoCapacity)
                    Aica.MidiSendBuffer.Enqueue(value);
            }
            if (size > Aica.MidiInputFifoCapacity)
                AicaMemory.CommonData->MIOVF = 1;
        }
    }
}
