using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed unsafe partial class AicaDsp
{
    private readonly Aica _aica;
    private readonly Instruction[] DecodedProgram = new Instruction[DspProgramSteps];
    private readonly DspState[] StateStorage = GC.AllocateArray<DspState>(1, pinned: true);

    [StructLayout(LayoutKind.Sequential)]
    internal partial struct DspState
    {
        internal fixed int TEMP[DspTemporaryEntries];
        internal fixed int MEMS[DspMemoryEntries];
        internal fixed int MIXS[DspMixEntries];

        internal uint RBP;
        internal uint RBL;
        internal uint MDEC_CT;

        // Native scratch across 16-step regions, reset at the start of each sample.
        // Save states remain sampled between complete DSP programs.
        internal int NativeAccumulator;
        internal fixed int MEMVAL[DspMemoryPipelineLength];
        internal int FRC_REG;
        internal int Y_REG;
        internal uint ADRS_REG;

        [MarshalAs(UnmanagedType.U1)]
        internal bool Stopped;

        [MarshalAs(UnmanagedType.U1)]
        internal bool Dirty;
    }
}
