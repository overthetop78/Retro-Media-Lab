using System.Numerics;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private sealed class DspState
        {
            public readonly ushort[] Coef = new ushort[64];
            public readonly ushort[] Madrs = new ushort[32];
            public readonly ulong[] Mpro = new ulong[128];
            public readonly int[] Temp = new int[128];
            public readonly int[] Mems = new int[32];
            public readonly int[] Mixs = new int[16];
            public readonly short[] Efreg = new short[16];
            public readonly short[] Exts = new short[2];

            public uint MdecCt;
            public int Inputs;
            public int Shifted;
            public int YReg;
            public ushort FrcReg;
            public ushort AdrsReg;
            public uint MrdValue;
            public int Rbl;
            public int Rbp;
            public int NeedRead;
            public uint IoAddr;
            public int NeedWrite;
            public ushort WriteData;
        }

    }
}
