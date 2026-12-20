namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public sealed class Sh4Execution
{
    internal Sh4Execution(Sh4Executor executor) => Executor = executor;

    internal Sh4Executor Executor { get; }

    public void Initialize() => Executor.Initialize();
    public void Run() => Executor.Run();
    public void Start() => Executor.Start();
    public void Stop() => Executor.Stop();
    public void Step() => Executor.Step();
    public void Reset(bool hard) => Executor.Reset(hard);
    public void ResetCache() => Executor.ResetCache();
    public void Terminate() => Executor.Terminate();

    /// <summary>Releases native execution resources on their owner while retaining the guest CPU state.</summary>
    public void ReleaseExecutionResources() => Executor.ReleaseExecutionResources();

    public void ResetCompiledBlocks() => Executor.ResetCache();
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
