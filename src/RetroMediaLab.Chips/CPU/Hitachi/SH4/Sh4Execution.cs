namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public sealed class Sh4Execution
{
    private Sh4Execution(Sh4Executor executor) => Executor = executor;

    internal Sh4Executor Executor { get; }

    public static Sh4Execution CreateInterpreter() => new(Sh4Executor.GetSh4Interpreter());

    public static Sh4Execution CreateRecompiler() => new(Sh4Executor.GetSh4Recompiler());

    public static void BindMachine(
        Action<ushort> writeBoardId, Func<ushort> readBoardId, Func<Sh4Execution> execution,
        Func<bool> readMuteAudio, Func<bool> readFastForward, Action requestReset,
        Func<bool> restartCpu, Action exit, Action<Sh4FirmwareTrapContext, uint> firmwareTrap)
    {
        Sh4DreamcastRuntime.BindMachine(writeBoardId, readBoardId, () => execution().Executor,
            readMuteAudio, readFastForward, requestReset, restartCpu, exit,
            (context, opcode) => firmwareTrap(new Sh4FirmwareTrapContext(context), opcode));
    }

    public void Initialize() => Executor.Initialize();
    public void Run() => Executor.Run();
    public void Start() => Executor.Start();
    public void Stop() => Executor.Stop();
    public void Step() => Executor.Step();
    public void Reset(bool hard) => Executor.Reset(hard);
    public void ResetCache() => Executor.ResetCache();
    public void Terminate() => Executor.Terminate();

#if !SH4_DYNAREC_NONE
    public void ResetCompiledBlocks() => ((Sh4RecompilerDriver)Executor).BlockManager.Reset();
#endif
}

public readonly struct Sh4FirmwareTrapContext
{
    private readonly Sh4Context _context;

    internal Sh4FirmwareTrapContext(Sh4Context context) => _context = context;

    public uint ProgramCounter
    {
        get => _context.ProgramCounter;
        set => _context.ProgramCounter = value;
    }

    public uint ProcedureRegister => _context.ProcedureRegister;
}
