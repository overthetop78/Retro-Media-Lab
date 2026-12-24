using System.IO;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    internal void SerializeChannels(BinaryWriter writer)
    {
        foreach (Channel channel in Channels)
        {
            writer.Write(channel.Sa);
            writer.Write(channel.Ca);
            writer.Write(channel.StepPosition.Full);
            writer.Write(channel.S0);
            writer.Write(channel.S1);
            writer.Write(channel.Loop.Looped);
            writer.Write(channel.Adpcm.Step);
            writer.Write(channel.Adpcm.LoopStartStep);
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

    internal void DeserializeChannels(BinaryReader reader)
    {
        foreach (Channel channel in Channels)
        {
            channel.Quiet = true;
            try
            {
                channel.Feg.CoefficientsValid = false;
                channel.Sa = reader.ReadUInt32();
                channel.Ca = reader.ReadUInt32();
                uint position = reader.ReadUInt32();
                if (position > SamplePositionFractionMask)
                    throw new InvalidDataException();
                channel.StepPosition.Full = position;
                channel.UpdatePitch();
                channel.S0 = reader.ReadInt32();
                channel.S1 = reader.ReadInt32();
                channel.Loop.Looped = reader.ReadByte();
                channel.UpdateLoop();
                channel.Adpcm.Step = reader.ReadInt32();
                channel.Adpcm.LoopStartStep = reader.ReadInt32();
                channel.Adpcm.LoopStartPreviousSample = reader.ReadInt32();
                channel.Adpcm.InLoop = reader.ReadBoolean();
                channel.NoiseState = reader.ReadUInt32();
                channel.UpdateAttenuations();
                channel.UpdateDspMix();

                channel.Aeg.Value = reader.ReadInt32();
                int aegState = reader.ReadInt32();
                if ((uint)aegState > (uint)EgState.Release)
                    throw new InvalidDataException();
                channel.SetAegState((EgState)aegState, initialize: false);
                channel.UpdateAeg();
                channel.Feg.Value = reader.ReadUInt32();
                int fegState = reader.ReadInt32();
                if ((uint)fegState > (uint)EgState.Release)
                    throw new InvalidDataException();
                channel.Feg.Previous1 = reader.ReadInt32();
                channel.Feg.Previous2 = reader.ReadInt32();
                channel.Feg.Fraction = reader.ReadInt32();
                channel.SetFegState((EgState)fegState, initialize: false);
                channel.UpdateFeg();
                channel.UpdateStreamStep();

                channel.Lfo.Counter = reader.ReadUInt32();
                channel.Lfo.State = reader.ReadByte();
                channel.UpdateLfo(true);
                if (channel.Lfo.Counter == 0 || channel.Lfo.Counter > channel.Lfo.StartValue)
                    throw new InvalidDataException();
                channel.Enabled = reader.ReadBoolean();
            }
            finally
            {
                channel.Quiet = false;
            }
        }
    }
}
