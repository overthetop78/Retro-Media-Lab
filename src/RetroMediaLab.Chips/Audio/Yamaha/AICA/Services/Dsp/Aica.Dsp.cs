using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaDsp
{
    private static readonly DspState[] StateStorage = GC.AllocateArray<DspState>(1, pinned: true);
    internal static ref DspState State => ref StateStorage[0];
    internal static nuint StateAddress => (nuint)Unsafe.AsPointer(ref State);
    internal static nuint DataAddress => (nuint)AicaMemory.DspData;

    internal static void Init()
    {
        RecTerm();
        State = default;
        State.RBL = 0x8000 - 1;
        State.RBP = 0;
        State.MDEC_CT = 1;
        State.Dirty = true;
        RecInit();
    }
    internal static void WriteProg(uint address)
    {
        if (address >= 0x3400 && address < 0x3C00) State.Dirty = true;
    }
    internal static void Term()
    {
        State.Stopped = true;
        RecTerm();
    }
    internal static void Step()
    {
        if (_termRequested) return;
        if (_executing) throw new InvalidOperationException(PortableStateError);
        _executionThread = Environment.CurrentManagedThreadId;
        _executing = true;
        try
        {
            if (_termRequested) return;
            if (State.Dirty)
            {
                State.Stopped = true;
                uint* program = AicaMemory.DspData->MPRO;
                for (int index = 0; index < PortableSteps * 4; index++)
                {
                    if (program[index] == 0) continue;
                    State.Stopped = false;
                    break;
                }
                if (!State.Stopped) DecodeProgram();
                InvalidateProgram();
                State.Dirty = false;
            }
            if (State.Stopped || _termRequested) return;
            if (_useDynarec) RunDynarecStep();
            else RunInterpreterStep();
        }
        catch
        {
            ClosePortableFrontend();
            throw;
        }
        finally
        {
            try { if (_termRequested) ClosePortableFrontend(); }
            finally { _executing = false; }
        }
    }
}
