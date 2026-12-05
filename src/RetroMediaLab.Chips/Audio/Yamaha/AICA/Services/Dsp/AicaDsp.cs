using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaDsp
{
    private static readonly DspState[] StateStorage = GC.AllocateArray<DspState>(1, pinned: true);

    internal static ref DspState State => ref StateStorage[0];
    internal static nuint StateAddress => (nuint)Unsafe.AsPointer(ref State);
    internal static nuint DataAddress => (nuint)AicaMemory.DspData;

    internal static void Init()
    {
        State = default;
        State.RBL = 0x8000 - 1;
        State.RBP = 0;
        State.MDEC_CT = 1;
        State.Dirty = true;
        RecInit();
    }

    internal static void WriteProg(uint address)
    {
        if (address >= 0x3400 && address < 0x3c00)
            State.Dirty = true;
    }

    internal static void Term()
    {
        State.Stopped = true;
        RecTerm();
    }

    internal static void Step()
    {
        if (State.Dirty)
        {
            State.Stopped = true;
            uint* program = AicaMemory.DspData->MPRO;
            for (int index = 0; index < 128 * 4; index++)
            {
                if (program[index] != 0)
                {
                    State.Stopped = false;
                    break;
                }
            }
            if (!State.Stopped) DecodeProgram();
#if !AICA_DSP_DYNAREC_NONE
            if (UseDynarec && NativeBackend != DspBackend.Interpreter && !State.Stopped)
                Recompile();
#endif
            State.Dirty = false;
        }
        if (State.Stopped)
            return;
#if !AICA_DSP_DYNAREC_NONE
        if (UseDynarec && NativeBackend != DspBackend.Interpreter)
        {
            RunDynarecStep();
            return;
        }
#endif
        RunInterpreterStep();
    }
}
