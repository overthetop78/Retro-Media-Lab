using System.Threading;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Arm7Register = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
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
            if (_portableRunning) throw new InvalidOperationException();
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
                    NativeCycleBudget = unchecked(NativeCycleBudget - (uint)Arm7ClockTicks);
                    Arm7ClockTicks = 0;
                    try { RunNativeSamples(frontend, samples, exitGeneration); }
                    finally
                    {
                        _nativeSampleActive = false;
                        RestoreCycleCarry();
                    }
                }
                else
                {
                    RestoreCycleCarry();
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

    private void RunNativeSamples(PortableFrontend frontend, uint samples, int exitGeneration)
    {
        _nativeSamplesRemaining = samples;
        _nativeExitGeneration = exitGeneration;
        _nativeSampleActive = false;
        while (_nativeSamplesRemaining != 0 && !_portableTermPending)
        {
            if (!_nativeSampleActive)
            {
                if (Volatile.Read(ref _executionExitGeneration) != exitGeneration)
                    break;
                if (!Enabled)
                {
                    _aica.Port.TimeStep();
                    LastAdvancedSamples++;
                    _nativeSamplesRemaining--;
                    continue;
                }
                NativeCycleBudget = unchecked(NativeCycleBudget + ArmCyclesPerSample);
                _nativeSampleActive = true;
            }
            if (unchecked((int)NativeCycleBudget) <= 0)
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
                NativeCycleBudget = unchecked(NativeCycleBudget + ArmCyclesPerSample);
                _nativeSampleActive = true;
            }
        }
        while (!_nativeSampleActive || unchecked((int)NativeCycleBudget) <= 0);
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
                throw new InvalidOperationException();
            _portableFrontend?.EnsureOwner();
            try { _portableFrontend?.Dispose(); }
            finally { _portableFrontend = null; }
        }
    }

    private void ClosePortableFrontend()
    {
        _portableFrontend?.EnsureOwner();
        try { _portableFrontend?.Dispose(); }
        finally
        {
            _portableFrontend = null;
            _portableTermPending = false;
            PortableWord(CompilationConstants.PointWord) = (uint)PortablePoint.None;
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
