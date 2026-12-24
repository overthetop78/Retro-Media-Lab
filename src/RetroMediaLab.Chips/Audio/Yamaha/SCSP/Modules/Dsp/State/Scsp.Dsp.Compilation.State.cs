using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct PortableContext
        {
            public int Inputs, Shifted, YReg;
            public uint FrcReg, AdrsReg, MrdValue;
            public int NeedRead, NeedWrite;
            public uint IoAddr, WriteData, MdecCt;
            public int Rbl, Rbp;
            public uint RingMask, RingBase, RamWords;
        }

        private sealed partial class PortableEmitter
        {
            private readonly Dynarec.RegionBuilder _builder;
            private readonly int _entry;
            private readonly ulong _generation;
            private readonly Stack<int> _joins = new();
            private int _step;

        }
    }
}
