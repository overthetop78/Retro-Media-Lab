using System.IO;
using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public sealed partial class Sh4Machine
{
    internal Sh4DreamcastRuntime Runtime { get; } = new();

    public Sh4Machine() => Platform = new Sh4MachinePlatform(Runtime.Platform);
    private Sh4AddressSpace Memory => Runtime.AddressSpace;
    private Sh4Scheduler Scheduler => Runtime.Scheduler;

    public const int MainClock = Sh4Scheduler.MainClock;
    public uint ProgramCounter => Runtime.Context.ProgramCounter;
    public Sh4MachinePlatform Platform { get; }

    public void SetDynarecEnabled(bool enabled) => Runtime.Configuration.DynarecEnabled = enabled;
    public void SetClock(int clock) => Runtime.Configuration.Sh4Clock = clock;
    public int CpuCycleRatio => Runtime.Configuration.CpuCycleRatio;

    /// <summary>Configures cycle accounting before execution is initialized. A change requires reinitializing execution.</summary>
    public void SetCpuCycleRatio(int ratio)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ratio);
        Runtime.Configuration.CpuCycleRatio = ratio;
    }

    public void AttachSerialFifoPeripheral(Sh4SerialPipe peripheral) =>
        Memory.SerialFifoPort.SetPipe(peripheral);

    public void DetachSerialFifoPeripheral(Sh4SerialPipe peripheral)
    {
        if (ReferenceEquals(Memory.SerialFifoPort.GetPipe(), peripheral))
            Memory.SerialFifoPort.SetPipe(null);
    }

    public void SetCable(int cable) => Runtime.Configuration.Cable = cable;
    public void SetRollbackEnabled(bool enabled) => Memory.Configuration.RollbackEnabled = enabled;
    public void BindContent(Func<(string Path, string GameId, string FileName)>? readContent) =>
        Runtime.ReadContent = readContent;

    public bool ReserveAddressSpace() => Memory.ExternalMemoryMap.ReserveAddressSpace();
    public void ReleaseAddressSpace() => Memory.ExternalMemoryMap.ReleaseAddressSpace();
    public void InitializeMappings() => Memory.ExternalMemoryMap.InitializeMappings();
    public void InitializeMemory() => Memory.InitializeMemory();
    public void ResetMemory(bool hard) => Memory.ResetMemory(hard);
    public void TerminateMemory() => Memory.TerminateMemory();
    public void MapDefaultMemory() => Memory.MapDefaultMemory();
    public void SetMemoryHandlers() => Memory.SetMemoryHandlers();
    public void ProtectWatchedMemory() => Memory.ExternalMemoryMap.ProtectWatchedMemory();
    public void UnprotectWatchedMemory() => Memory.ExternalMemoryMap.UnprotectWatchedMemory();
    public void ResetMemoryWatch() => Memory.ExternalMemoryMap.ResetMemoryWatch();

    public void FlushMmuTable() => Memory.FlushMmuTable();
    public void SetMmuState() => Memory.SetMmuState();
    public void SerializeRegisters(BinaryWriter writer, bool rollback) => Memory.SerializeRegisters(writer, rollback);
    public void DeserializeRegisters(BinaryReader reader, bool rollback) =>
        Memory.DeserializeRegisters(reader, rollback);
    public void SerializeTimerAndMmu(BinaryWriter writer) => Memory.SerializeTimerAndMmu(writer);
    public void DeserializeTimerAndMmu(BinaryReader reader) => Memory.DeserializeTimerAndMmu(reader);

    public void ResetScheduler(bool hard) => Scheduler.Reset(hard);
    public ulong GetClockCycles() => Scheduler.Now64();
    public void RecomputeNextEvent() => Scheduler.RecomputeNext();

    public void WriteDmaOperation(uint operation) => Runtime.Dma.DmaOperation = operation;
    public void WritePortAData(uint data) => Runtime.BusState.PortAData = data;
    public void WritePortAControl(uint control) => Runtime.BusState.PortAControl = control;

    public void SetUserDataDirectory(string directory) => Memory.Platform.SetUserDataDirectory(directory);
    public string GetWritableDataPath(string name) => Memory.Platform.GetWritableDataPath(name);
    public void TerminateDebugger() => Runtime.Debugger.Terminate();
    public void SetUpSerialPort() => Memory.SerialFifoPort.SetUpPtyPipe();
    public static bool IsInstructionException(Exception exception) => exception is Sh4InstructionException;



    public static void Verify(bool condition,
        [CallerArgumentExpression(nameof(condition))] string expression = "",
        [CallerMemberName] string function = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0) => Sh4HostRuntime.Verify(condition, expression, function, file, line);

    public static void Die(string reason,
        [CallerMemberName] string function = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0) => Sh4HostRuntime.Die(reason, function, file, line);
}

public sealed class Sh4MachinePlatform
{
    private readonly Sh4Platform _platform;

    internal Sh4MachinePlatform(Sh4Platform platform) => _platform = platform;

    public Sh4PlatformSystem System { get => _platform.System; set => _platform.System = value; }
    public uint RamSize { get => _platform.RamSize; set => _platform.RamSize = value; }
    public uint RamMask { get => _platform.RamMask; set => _platform.RamMask = value; }
    public uint VramSize { get => _platform.VramSize; set => _platform.VramSize = value; }
    public uint VramMask { get => _platform.VramMask; set => _platform.VramMask = value; }
    public uint AramSize { get => _platform.AramSize; set => _platform.AramSize = value; }
    public uint AramMask { get => _platform.AramMask; set => _platform.AramMask = value; }
    public uint BiosSize { get => _platform.BiosSize; set => _platform.BiosSize = value; }
    public uint FlashSize { get => _platform.FlashSize; set => _platform.FlashSize = value; }
    public bool IsArcade => _platform.IsArcade;
    public bool IsConsole => _platform.IsConsole;
    public bool IsNaomi => _platform.IsNaomi;
}
