using System.IO;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed unsafe partial class AicaDsp
{
    internal partial struct DspState
    {
        internal void Serialize(BinaryWriter writer)
        {
            for (int i = 0; i < DspTemporaryEntries; i++)
                writer.Write(TEMP[i]);
            for (int i = 0; i < DspMemoryEntries; i++)
                writer.Write(MEMS[i]);
            for (int i = 0; i < DspMixEntries; i++)
                writer.Write(MIXS[i]);
            writer.Write(RBP);
            writer.Write(RBL);
            writer.Write(MDEC_CT);
        }

        internal void Deserialize(BinaryReader reader)
        {
            DspState restored = this;
            for (int i = 0; i < DspTemporaryEntries; i++)
                restored.TEMP[i] = reader.ReadInt32();
            for (int i = 0; i < DspMemoryEntries; i++)
                restored.MEMS[i] = reader.ReadInt32();
            for (int i = 0; i < DspMixEntries; i++)
                restored.MIXS[i] = reader.ReadInt32();
            restored.RBP = reader.ReadUInt32();
            restored.RBL = reader.ReadUInt32();
            restored.MDEC_CT = reader.ReadUInt32();
            // Publish only after the complete DSP payload has been read.
            restored.Dirty = true;
            this = restored;
        }
    }
}
