namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed class Sh4DreamcastRuntime
{
    internal Func<(string Path, string GameId, string FileName)>? ReadContent { get; set; }
    internal (string Path, string GameId, string FileName) Content =>
        ReadContent?.Invoke() ?? (string.Empty, string.Empty, string.Empty);
    private Action<ushort> _writeBoardId = null!;
    private Func<ushort> _readBoardId = null!;
    private Func<Sh4Executor> _executor = null!;
    private Func<bool> _readMuteAudio = null!;
    private Func<bool> _readFastForward = null!;
    private Action _requestReset = null!;
    private Func<bool> _restartCpu = null!;
    private Action _exit = null!;

    internal Sh4DreamcastRuntime()
    {
        Configuration = new Sh4Configuration();
        Platform = new Sh4Platform(Configuration, value => _writeBoardId(value), () => _readBoardId());
        Debugger = new Sh4Debugger();
        AddressSpace = new Sh4AddressSpace(Configuration, Platform, Debugger, ResetCodeCache);
    }

    internal Sh4Configuration Configuration { get; }
    internal Sh4Platform Platform { get; }
    internal Sh4Debugger Debugger { get; }
    internal Sh4AddressSpace AddressSpace { get; }
    internal Sh4Context Context => AddressSpace.RecompilerContext;
    internal Sh4Scheduler Scheduler => AddressSpace.Scheduler;
    internal Sh4DmaRegisters Dma => AddressSpace.DmaRegisters;
    internal Sh4BusStateController BusState => AddressSpace.BusStateRegisters;
    internal Sh4Interpreter Interpreter => (Sh4Interpreter)_executor();
    internal bool MuteAudio => _readMuteAudio();
    internal bool FastForwardMode => _readFastForward?.Invoke() ?? false;

    internal void BindMachine(
        Action<ushort> writeBoardId, Func<ushort> readBoardId, Func<Sh4Executor> executor,
        Func<bool> readMuteAudio, Func<bool> readFastForward, Action requestReset,
        Func<bool> restartCpu, Action exit, Action<Sh4Context, uint> firmwareTrap)
    {
        _writeBoardId = writeBoardId;
        _readBoardId = readBoardId;
        _executor = executor;
        _readMuteAudio = readMuteAudio;
        _readFastForward = readFastForward;
        _requestReset = requestReset;
        _restartCpu = restartCpu;
        _exit = exit;
        AddressSpace.FirmwareTrap = firmwareTrap;
    }

    internal void ResetCodeCache() => _executor().ResetCache();
    internal void RequestReset() => _requestReset();
    internal bool RestartCpu() => _restartCpu();
    internal void Exit() => _exit();
}

internal static class Sh4Reios
{
    internal static void Trap(Sh4Context context, uint opcode) => context.AddressSpace.FirmwareTrap(context, opcode);
}
