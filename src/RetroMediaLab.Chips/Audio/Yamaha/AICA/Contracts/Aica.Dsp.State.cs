using System.IO;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaDsp
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct DspState
    {
        internal fixed int TEMP[128];
        internal fixed int MEMS[32];
        internal fixed int MIXS[16];

        internal uint RBP;
        internal uint RBL;
        internal uint MDEC_CT;

        // Native scratch across 16-step regions, reset at the start of each sample.
        // Save states remain sampled between complete DSP programs.
        internal int NativeAccumulator;
        internal int SHIFTED;
        internal int B;
        internal fixed int MEMVAL[4];
        internal int FRC_REG;
        internal int Y_REG;
        internal uint ADRS_REG;

        [MarshalAs(UnmanagedType.U1)]
        internal bool Stopped;

        [MarshalAs(UnmanagedType.U1)]
        internal bool Dirty;

        internal void Serialize(BinaryWriter writer)
        {
            for (int i = 0; i < 128; i++)
                writer.Write(TEMP[i]);
            for (int i = 0; i < 32; i++)
                writer.Write(MEMS[i]);
            for (int i = 0; i < 16; i++)
                writer.Write(MIXS[i]);
            writer.Write(RBP);
            writer.Write(RBL);
            writer.Write(MDEC_CT);
        }

        internal void Deserialize(BinaryReader reader)
        {
            for (int i = 0; i < 128; i++)
                TEMP[i] = reader.ReadInt32();
            for (int i = 0; i < 32; i++)
                MEMS[i] = reader.ReadInt32();
            for (int i = 0; i < 16; i++)
                MIXS[i] = reader.ReadInt32();
            RBP = reader.ReadUInt32();
            RBL = reader.ReadUInt32();
            MDEC_CT = reader.ReadUInt32();
            // Compiled instructions embed MPRO and ring parameters restored above.
            Dirty = true;
        }

    }
}
