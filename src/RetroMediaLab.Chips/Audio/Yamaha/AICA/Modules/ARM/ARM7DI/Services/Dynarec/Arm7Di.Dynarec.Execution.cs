using System.Threading;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Arm7DiCompilationConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7DiCompilationConstants;
using Arm7Register = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private readonly object PortableGate = new();
    private PortableFrontend? _portableFrontend;
    private bool _portableRunning;
    private bool _portableTermPending;
    private bool _useDynarec = true;
    private int _executionExitGeneration;
    internal uint LastAdvancedSamples { get; private set; }
    internal void RequestExecutionExit() => Interlocked.Increment(ref _executionExitGeneration);


    internal bool UseDynarec
    {
        get => _useDynarec;
        set
        {
            lock (PortableGate)
            {
                if (value) _ = Dynarec.HostTarget.Current;
                _useDynarec = value;
            }
        }
    }

    private void RunSelected(uint samples)
    {
        lock (PortableGate)
        {
            if (_portableRunning) throw new InvalidOperationException(Arm7DiCompilationConstants.StateError);
            int exitGeneration = Volatile.Read(ref _executionExitGeneration);
            LastAdvancedSamples = 0;
            _portableRunning = true;
            PortableFrontend? frontend = null;
            try
            {
                bool native = _useDynarec;
                if (native)
                {
                    frontend = _portableFrontend ??= new PortableFrontend(this);
                    frontend.BeginBatch();
                }
                for (uint sample = 0; sample < samples && !_portableTermPending; sample++)
                {
                    if (Volatile.Read(ref _executionExitGeneration) != exitGeneration) break;
                    if (native)
                    {
                        if (Enabled)
                        {
                            Reg[(int)Arm7Register.CYCL_CNT].I = unchecked(Reg[(int)Arm7Register.CYCL_CNT].I + ArmCyclesPerSample);
                            while (unchecked((int)Reg[(int)Arm7Register.CYCL_CNT].I) > 0 && !_portableTermPending)
                            {
                                if (Reg[(int)Arm7Register.INTR_PEND].I != 0)
                                    CPUFiq();
                                uint address = ArmNextPC;
                                Reg[15].I = unchecked(address + Arm7DiCompilationConstants.PcOperandAdvance);
                                uint opcode = CPUReadMemoryQuick(address);
                                ArmNextPC = unchecked(ArmNextPC + Arm7DiCompilationConstants.InstructionBytes);
                                frontend!.ExecuteBody(opcode, address);
                            }
                        }
                    }
                    else
                    {
                        RunInterpreter(ArmCyclesPerSample);
                    }
                    if (!_portableTermPending)
                    {
                        _aica.Port.TimeStep();
                        LastAdvancedSamples++;
                    }
                }
            }
            finally
            {
                try { frontend?.EndBatch(); }
                finally
                {
                    _portableRunning = false;
                    if (_portableTermPending)
                        ClosePortableFrontend();
                }
            }
        }
    }

    private void InvalidatePortableCode()
    {
        lock (PortableGate)
            _portableFrontend?.Invalidate();
    }

    internal void ReleaseExecutionResources()
    {
        lock (PortableGate)
        {
            if (_portableRunning)
                throw new InvalidOperationException(Arm7DiCompilationConstants.StateError);
            _portableFrontend?.Dispose();
            _portableFrontend = null;
        }
    }

    private void ClosePortableFrontend()
    {
        try { _portableFrontend?.Dispose(); }
        finally
        {
            _portableFrontend = null;
            _portableTermPending = false;
            PortableWord(Arm7DiCompilationConstants.PointWord) = (uint)Arm7DiCompilationConstants.Point.None;
        }
    }

    private void TermPortable()
    {
        lock (PortableGate)
        {
            if (_portableRunning)
            {
                _portableTermPending = true;
                _portableFrontend?.RequestStop();
                return;
            }
            ClosePortableFrontend();
        }
    }
}
