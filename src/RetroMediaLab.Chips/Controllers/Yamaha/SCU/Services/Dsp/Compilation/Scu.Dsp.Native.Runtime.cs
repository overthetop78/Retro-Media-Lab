using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;

public sealed partial class Scu
{
    private readonly object _dspNativeGate = new();
    private DspPortableFrontend? _dspPortable;
    private ScuDspExecutionMode _dspExecutionMode;
    private bool _dspNativeExecuting;
    private bool _disposed;

    public ScuDspExecutionMode DspExecutionMode
    {
        get => _dspExecutionMode;
        set
        {
            lock (_dspNativeGate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (_dspNativeExecuting) throw new InvalidOperationException(DspPortableStateError);
                if (value is not (ScuDspExecutionMode.Interpreter or ScuDspExecutionMode.X64 or
                    ScuDspExecutionMode.X86 or ScuDspExecutionMode.Arm64))
                    throw new ArgumentOutOfRangeException(nameof(value));
                if (value != ScuDspExecutionMode.Interpreter)
                {
                    Dynarec.HostArchitecture required = value switch
                    {
                        ScuDspExecutionMode.X64 => Dynarec.HostArchitecture.X64,
                        ScuDspExecutionMode.X86 => Dynarec.HostArchitecture.X86,
                        _ => Dynarec.HostArchitecture.Arm64
                    };
                    if (Dynarec.HostTarget.Current.Architecture != required)
                        throw new PlatformNotSupportedException(DspPortableStateError);
                }
                _dspExecutionMode = value;
            }
        }
    }

    private void ClearDspBlocks() => InvalidateDspProgram();
    private void InvalidateDspProgram()
    {
        lock (_dspNativeGate) _dspPortable?.Invalidate();
    }
    private void WriteDspProgramWord(byte address, uint value)
    {
        lock (_dspNativeGate)
        {
            if (_dsp.ProgramRam[address] == value) return;
            _dspPortable?.InvalidateWord(address);
            _dsp.ProgramRam[address] = value;
        }
    }

    public void ReleaseExecutionResources()
    {
        lock (_dspNativeGate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_dspNativeExecuting) throw new InvalidOperationException(DspPortableStateError);
            _dspPortable?.Dispose();
            _dspPortable = null;
        }
    }

    public void Dispose()
    {
        lock (_dspNativeGate)
        {
            if (_disposed) return;
            _disposed = true;
            _dspPortable?.RequestStop();
            if (!_dspNativeExecuting) ClosePortableDsp();
        }
    }
    private void ClosePortableDsp()
    {
        DspPortableFrontend? frontend = _dspPortable;
        _dspPortable = null;
        frontend?.Dispose();
    }

    private unsafe void ExecuteDspCompiled(uint timing, ref int dmaCycles)
    {
        lock (_dspNativeGate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_dspNativeExecuting) throw new InvalidOperationException(DspPortableStateError);
            _dspNativeExecuting = true;
            try
            {
                fixed (DspHardwareState* hardware = &_dspHardware)
                {
                    _dspPortable ??= new DspPortableFrontend(this, (nint)hardware);
                    _dspPortable.BindHardware((nint)hardware);
                    try
                    {
                        while (timing > 0 && _dspHardware.ProgControlPort.EX != 0 && !_disposed)
                        {
                            CheckDspBreakpoints();
                            if (_disposed) break;
                            byte pc = _dspHardware.PC;
                            uint instruction = _dsp.ProgramRam[pc];
                            bool active = _dmaQueue[0].Status == DmaStatusActive;
                            if (active)
                            {
                                ScuDmaTick(ref _dmaQueue[0]);
                                dmaCycles -= (int)DspClockDivider;
                            }
                            bool changed = instruction != _dsp.ProgramRam[pc];
                            bool single = changed || active || _breakpoints.NumberOfCodeBreakpoints != 0 ||
                                timing < DspBudgetGroupInstructions;
                            int length = single ? 1 : timing >= DspCompiledBlockLength ? DspCompiledBlockLength : DspBudgetGroupInstructions;
                            uint budget = single ? 1u : timing - timing % (uint)length;
                            uint used = _dspPortable.Execute(budget, length, changed ? instruction : null);
                            if (_dspHardware.ProgControlPort.EX == 0)
                            {
                                timing = 0;
                                continue;
                            }
                            if (_disposed) break;
                            if (used == 0 || used > timing) throw new InvalidOperationException(DspPortableStateError);
                            timing -= used;
                        }
                    }
                    finally { _dspPortable?.UnbindHardware(); }
                }
            }
            finally
            {
                _dspNativeExecuting = false;
                if (_disposed) ClosePortableDsp();
            }
        }
    }

    private void CheckDspBreakpoints()
    {
        for (int i = 0; i < _breakpoints.NumberOfCodeBreakpoints; i++)
            if (_dspHardware.PC == _breakpoints.CodeBreakpoints[i].Address && _breakpoints.InBreakpoint == 0)
            {
                _breakpoints.InBreakpoint = 1;
                try
                {
                    _breakpoints.BreakpointCallback?.Invoke(_breakpoints.CodeBreakpoints[i].Address);
                }
                finally
                {
                    _breakpoints.InBreakpoint = 0;
                }
            }
    }

    private void ExecuteCompiledDspDma(int kind, uint instruction)
    {
        switch (kind)
        {
            case 0:
                DspDma01(instruction);
                break;
            case 1:
                DspDma02(instruction);
                break;
            case 2:
                DspDma03(instruction);
                break;
            case 3:
                DspDma04(instruction);
                break;
            case 4:
                DspDma05(instruction);
                break;
            case 5:
                DspDma06(instruction);
                break;
            case 6:
                DspDma07(instruction);
                break;
            case 7:
                DspDma08(instruction);
                break;
        }
    }
}
