namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;

internal sealed partial class Scd
{
    internal void ConfigureSubCpuExecution(bool useDynamicBlocks, bool useNativeBlocks, bool useWorker)
    {
        CloseSubCpuWorker();
        _cpu.UseDynamicBlocks = useDynamicBlocks;
        UseNative68000Blocks = useNativeBlocks;
        UseSubCpuWorker = useWorker;
    }

    public void RunSubCpu(uint cycles)
    {
        EnsureSubCpuWorker();
        if (NeedsSubCpuDispatch)
            ExecuteSubCpuOperation(cycles, static (board, deadline) => board.RunSubCpuCore(deadline));
        else
            RunSubCpuCore(cycles);
    }

    private void RunSubCpuCore(uint cycles)
    {
        if (UseNative68000Blocks)
            _cpu.RunNative(cycles);
        else if (_cpu.UseDynamicBlocks)
            _cpu.RunDynamic(cycles);
        else
            _cpu.Run(cycles);
    }

    public void ClearSubExecutionState()
    {
        if (NeedsSubCpuDispatch) ExecuteSubCpuOperation(_cpu.ClearExecutionState);
        else _cpu.ClearExecutionState();
    }

    public int SubRefreshDeadline
    {
        get => NeedsSubCpuDispatch ? ReadSubCpu(() => _cpu.RefreshDeadline) : _cpu.RefreshDeadline;
        set { if (NeedsSubCpuDispatch) ExecuteSubCpuOperation(value, static (board, requested) => board._cpu.RefreshDeadline = requested); else _cpu.RefreshDeadline = value; }
    }
    public uint SubAddressErrorControl
    {
        get => NeedsSubCpuDispatch ? ReadSubCpu(() => _cpu.AddressErrorControl) : _cpu.AddressErrorControl;
        set { if (NeedsSubCpuDispatch) ExecuteSubCpuOperation(value, static (board, requested) => board._cpu.AddressErrorControl = requested); else _cpu.AddressErrorControl = value; }
    }

    public void ReleaseSubExecutionResources() => _cpu.ReleaseExecutionResources();

    internal bool IsMainRefreshWindowElapsed()
        => NeedsHostCpuDispatch
            ? ReadHostCpu(() => _host.MainCycles >= _host.MainRefreshDeadline)
            : _host.MainCycles >= _host.MainRefreshDeadline;

    public void ResetSubCpu()
    {
        if (NeedsSubCpuDispatch) ExecuteSubCpuOperation(_cpu.Reset);
        else _cpu.Reset();
    }
    public void HaltSubCpu()
    {
        if (NeedsSubCpuDispatch) ExecuteSubCpuOperation(_cpu.Halt);
        else _cpu.Halt();
    }
    public void ReleaseSubHalt()
    {
        if (NeedsSubCpuDispatch) ExecuteSubCpuOperation(_cpu.ClearHalt);
        else _cpu.ClearHalt();
    }
    public void ReleaseSubWait()
    {
        if (NeedsSubCpuDispatch) ExecuteSubCpuOperation(_cpu.ClearWait);
        else _cpu.ClearWait();
    }

    private int MainCycles { get => NeedsHostCpuDispatch ? ReadHostCpu(() => _host.MainCycles) : _host.MainCycles; set { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation(value, static (board, requested) => board._host.MainCycles = requested); else _host.MainCycles = value; } }
    private uint MainRunDeadline { get => NeedsHostCpuDispatch ? ReadHostCpu(() => _host.MainRunDeadline) : _host.MainRunDeadline; set { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation(value, static (board, requested) => board._host.MainRunDeadline = requested); else _host.MainRunDeadline = value; } }
    private uint MainSuspensionMask { get => NeedsHostCpuDispatch ? ReadHostCpu(() => _host.MainSuspensionMask) : _host.MainSuspensionMask; set { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation(value, static (board, requested) => board._host.MainSuspensionMask = requested); else _host.MainSuspensionMask = value; } }
    private uint MainPollingProgramCounter { get => NeedsHostCpuDispatch ? ReadHostCpu(() => _host.MainPollingProgramCounter) : _host.MainPollingProgramCounter; set { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation(value, static (board, requested) => board._host.MainPollingProgramCounter = requested); else _host.MainPollingProgramCounter = value; } }
    private uint MainPollingDeadline { get => NeedsHostCpuDispatch ? ReadHostCpu(() => _host.MainPollingDeadline) : _host.MainPollingDeadline; set { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation(value, static (board, requested) => board._host.MainPollingDeadline = requested); else _host.MainPollingDeadline = value; } }
    private uint MainPollingFlags { get => NeedsHostCpuDispatch ? ReadHostCpu(() => _host.MainPollingFlags) : _host.MainPollingFlags; set { if (NeedsHostCpuDispatch) ExecuteHostCpuOperation(value, static (board, requested) => board._host.MainPollingFlags = requested); else _host.MainPollingFlags = value; } }

    public int SubCycles { get => NeedsSubCpuDispatch ? ReadSubCpu(() => _cpu.Cycles) : _cpu.Cycles; set { if (NeedsSubCpuDispatch) ExecuteSubCpuOperation(value, static (board, requested) => board._cpu.Cycles = requested); else _cpu.Cycles = value; } }
    public uint SubRunDeadline { get => NeedsSubCpuDispatch ? ReadSubCpu(() => _cpu.RunDeadline) : _cpu.RunDeadline; set { if (NeedsSubCpuDispatch) ExecuteSubCpuOperation(value, static (board, requested) => board._cpu.RunDeadline = requested); else _cpu.RunDeadline = value; } }
    public uint SubProgramCounter => NeedsSubCpuDispatch ? ReadSubCpu(() => _cpu.ProgramCounter) : _cpu.ProgramCounter;
    public uint SubSuspensionMask { get => NeedsSubCpuDispatch ? ReadSubCpu(() => _cpu.SuspensionMask) : _cpu.SuspensionMask; set { if (NeedsSubCpuDispatch) ExecuteSubCpuOperation(value, static (board, requested) => board._cpu.SuspensionMask = requested); else _cpu.SuspensionMask = value; } }
    public uint SubPollingProgramCounter { get => NeedsSubCpuDispatch ? ReadSubCpu(() => _cpu.PollingProgramCounter) : _cpu.PollingProgramCounter; set { if (NeedsSubCpuDispatch) ExecuteSubCpuOperation(value, static (board, requested) => board._cpu.PollingProgramCounter = requested); else _cpu.PollingProgramCounter = value; } }
    public uint SubPollingDeadline { get => NeedsSubCpuDispatch ? ReadSubCpu(() => _cpu.PollingDeadline) : _cpu.PollingDeadline; set { if (NeedsSubCpuDispatch) ExecuteSubCpuOperation(value, static (board, requested) => board._cpu.PollingDeadline = requested); else _cpu.PollingDeadline = value; } }
    public uint SubPollingFlags { get => NeedsSubCpuDispatch ? ReadSubCpu(() => _cpu.PollingFlags) : _cpu.PollingFlags; set { if (NeedsSubCpuDispatch) ExecuteSubCpuOperation(value, static (board, requested) => board._cpu.PollingFlags = requested); else _cpu.PollingFlags = value; } }
}
