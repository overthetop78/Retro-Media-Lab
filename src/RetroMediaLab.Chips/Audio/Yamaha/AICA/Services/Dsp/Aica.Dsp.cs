using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaDsp
{
    private readonly Aica _aica;

    internal AicaDsp(Aica aica) => _aica = aica;

    private readonly DspState[] StateStorage = GC.AllocateArray<DspState>(1, pinned: true);
    internal ref DspState State => ref StateStorage[0];
    internal nuint StateAddress => (nuint)Unsafe.AsPointer(ref State);
    internal nuint DataAddress => (nuint)_aica.Memory.DspData;

    internal void Init()
    {
        RecTerm();
        State = default;
        State.RBL = 0x8000 - 1;
        State.RBP = 0;
        State.MDEC_CT = 1;
        State.Dirty = true;
        RecInit();
    }
    internal void WriteProg(uint address)
    {
        if (address >= 0x3400 && address < 0x3C00) State.Dirty = true;
    }
    internal void Term()
    {
        State.Stopped = true;
        RecTerm();
    }
    internal void Step()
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
                uint* program = _aica.Memory.DspData->MPRO;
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
