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
            bool dspBatch = false;
            try
            {
                _aica.Dsp.BeginBatch();
                dspBatch = true;
                bool native = _useDynarec;
                if (native)
                {
                    frontend = _portableFrontend ??= new PortableFrontend(this);
                    frontend.BeginBatch();
                }
                if (native)
                {
                    RunNativeSamples(frontend!, samples, exitGeneration);
                }
                else
                {
                    for (uint sample = 0; sample < samples && !_portableTermPending; sample++)
                    {
                        if (Volatile.Read(ref _executionExitGeneration) != exitGeneration) break;
                        RunInterpreter(ArmCyclesPerSample);
                        if (!_portableTermPending)
                        {
                            _aica.Port.TimeStep();
                            LastAdvancedSamples++;
                        }
                    }
                }
            }
            finally
            {
                try
                {
                    if (dspBatch) _aica.Dsp.EndBatch();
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
    }

    private uint _nativeSamplesRemaining;
    private int _nativeExitGeneration;
    private bool _nativeSampleActive;

    private void RunNativeSamples(PortableFrontend frontend, uint samples, int exitGeneration)
    {
        _nativeSamplesRemaining = samples;
        _nativeExitGeneration = exitGeneration;
        _nativeSampleActive = false;
        while (_nativeSamplesRemaining != 0 && !_portableTermPending &&
            Volatile.Read(ref _executionExitGeneration) == exitGeneration)
        {
            if (!_nativeSampleActive)
            {
                if (!Enabled)
                {
                    _aica.Port.TimeStep();
                    LastAdvancedSamples++;
                    _nativeSamplesRemaining--;
                    continue;
                }
                Reg[(int)Arm7Register.CYCL_CNT].I = unchecked(
                    Reg[(int)Arm7Register.CYCL_CNT].I + ArmCyclesPerSample);
                _nativeSampleActive = true;
            }
            if (unchecked((int)Reg[(int)Arm7Register.CYCL_CNT].I) <= 0)
            {
                AdvanceNativeSample();
                continue;
            }
            if (Reg[(int)Arm7Register.INTR_PEND].I != 0)
                CPUFiq();
            frontend.ExecuteBody(ArmNextPC);
        }
    }

    private uint AdvanceNativeSample()
    {
        do
        {
            if (_portableTermPending) return 0;
            _aica.Port.TimeStep();
            LastAdvancedSamples++;
            _nativeSamplesRemaining--;
            _nativeSampleActive = false;
            if (_nativeSamplesRemaining == 0 || _portableTermPending ||
                Volatile.Read(ref _executionExitGeneration) != _nativeExitGeneration)
                return 0;
            if (Enabled)
            {
                Reg[(int)Arm7Register.CYCL_CNT].I = unchecked(
                    Reg[(int)Arm7Register.CYCL_CNT].I + ArmCyclesPerSample);
                _nativeSampleActive = true;
            }
        }
        while (!_nativeSampleActive || unchecked((int)Reg[(int)Arm7Register.CYCL_CNT].I) <= 0);
        return 1;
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
