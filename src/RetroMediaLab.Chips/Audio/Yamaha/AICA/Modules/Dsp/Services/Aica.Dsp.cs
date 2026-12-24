using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed unsafe partial class AicaDsp
{
    internal AicaDsp(Aica aica) => _aica = aica;

    internal ref DspState State => ref StateStorage[0];
    internal nuint StateAddress => (nuint)Unsafe.AsPointer(ref State);

    internal void Init()
    {
        RequestExecutionTermination();
        State = default;
        RefreshRingBuffer();
        State.MDEC_CT = 1;
        State.Dirty = true;
        _termRequested = false;
    }
    internal void WriteProg(uint address)
    {
        if (address >= DspProgramAddress && address < DspProgramEnd) State.Dirty = true;
    }
    internal void RefreshRingBuffer()
    {
        AicaCommonData* common = _aica.Memory.CommonData;
        uint length = (DspRingMinimumSamples << (int)common->RBL) - 1;
        uint address = (common->RBP * DspRingBaseAddressUnit) & _aica.Port.RamMask;
        if (State.RBL != length || State.RBP != address)
        {
            State.RBL = length;
            State.RBP = address;
            State.Dirty = true;
        }
    }
    internal void Term()
    {
        State.Stopped = true;
        RequestExecutionTermination();
    }
    internal void Step()
    {
        if (_termRequested) return;
        if (_executing) throw new InvalidOperationException();
        _executionThread = Environment.CurrentManagedThreadId;
        _executing = true;
        Exception? executionError = null;
        try
        {
            if (_termRequested) return;
            if (State.Dirty)
            {
                State.Stopped = true;
                uint* program = _aica.Memory.DspData->MPRO;
                for (int index = 0; index < DspProgramSteps * DspInstructionWords; index++)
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
        catch (Exception error)
        {
            executionError = error;
            throw;
        }
        finally
        {
            try { if (executionError is not null || _termRequested) ClosePortableFrontend(); }
            catch (Exception cleanupError) when (executionError is not null)
            {
                throw new AggregateException(executionError, cleanupError);
            }
            finally { _executing = false; }
        }
    }
}
