namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal static class Sh4DreamcastRuntime
{
    internal static Func<(string Path, string GameId, string FileName)>? ReadContent { get; set; }
    internal static (string Path, string GameId, string FileName) Content =>
        ReadContent?.Invoke() ?? (string.Empty, string.Empty, string.Empty);
    private static Action<ushort> _writeBoardId = null!;
    private static Func<ushort> _readBoardId = null!;
    private static Func<Sh4Executor> _executor = null!;
    private static Func<bool> _readMuteAudio = null!;
    private static Func<bool> _readFastForward = null!;
    private static Action _requestReset = null!;
    private static Func<bool> _restartCpu = null!;
    private static Action _exit = null!;
    private static Action<Sh4Context, uint> _firmwareTrap = null!;

    internal static Sh4Configuration Configuration { get; } = new();
    internal static Sh4Platform Platform { get; } = new(Configuration, value => _writeBoardId(value), () => _readBoardId());
    internal static Sh4Debugger Debugger { get; } = new();
    internal static Sh4AddressSpace AddressSpace { get; } = new();
    internal static Sh4Context Context => AddressSpace.RecompilerContext;
    internal static Sh4Scheduler Scheduler => AddressSpace.Scheduler;
    internal static Sh4DmaRegisters Dma => AddressSpace.DmaRegisters;
    internal static Sh4BusStateController BusState => AddressSpace.BusStateRegisters;
    internal static Sh4Interpreter Interpreter => (Sh4Interpreter)_executor();
    internal static bool MuteAudio => _readMuteAudio();
    internal static bool FastForwardMode => _readFastForward?.Invoke() ?? false;

    internal static void BindMachine(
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
        _firmwareTrap = firmwareTrap;
    }

    internal static void ResetCodeCache() => _executor().ResetCache();
    internal static void RequestReset() => _requestReset();
    internal static bool RestartCpu() => _restartCpu();
    internal static void Exit() => _exit();
    internal static void Trap(Sh4Context context, uint opcode) => _firmwareTrap(context, opcode);
}

internal static class Sh4Reios
{
    internal static void Trap(Sh4Context context, uint opcode) => Sh4DreamcastRuntime.Trap(context, opcode);
}
