namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private DspState _dsp = new();
        private readonly Scsp.Dsp.Instruction[] _decodedProgram = new Scsp.Dsp.Instruction[ProgramStepCount];
        private readonly Memory<byte> _soundRam;

        private sealed class DspState
        {
            public readonly ushort[] Coef = new ushort[CoefficientCount];
            public readonly ushort[] Madrs = new ushort[MemoryAddressCount];
            public readonly ulong[] Mpro = new ulong[ProgramStepCount];
            public readonly int[] Temp = new int[TempRegisterCount];
            public readonly int[] Mems = new int[MemoryRegisterCount];
            public readonly int[] Mixs = new int[MixRegisterCount];
            public readonly short[] Efreg = new short[EffectRegisterCount];
            public readonly short[] Exts = new short[ExternalInputCount];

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
