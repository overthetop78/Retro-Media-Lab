using System.IO;
using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public static partial class Sh4Machine
{
    private static Sh4AddressSpace Memory => Sh4DreamcastRuntime.AddressSpace;
    private static Sh4Scheduler Scheduler => Sh4DreamcastRuntime.Scheduler;

    public const int MainClock = Sh4Scheduler.MainClock;
    public static uint ProgramCounter => Sh4DreamcastRuntime.Context.ProgramCounter;
    public static Sh4MachinePlatform Platform { get; } = new(Sh4DreamcastRuntime.Platform);

    public static void SetDynarecEnabled(bool enabled) => Sh4DreamcastRuntime.Configuration.DynarecEnabled = enabled;
    public static void SetClock(int clock) => Sh4DreamcastRuntime.Configuration.Sh4Clock = clock;
    public static void AttachSerialFifoPeripheral(Sh4SerialPipe peripheral) =>
        Sh4SerialFifoPort.Instance.SetPipe(peripheral);

    public static void DetachSerialFifoPeripheral(Sh4SerialPipe peripheral)
    {
        if (ReferenceEquals(Sh4SerialFifoPort.Instance.GetPipe(), peripheral))
            Sh4SerialFifoPort.Instance.SetPipe(null);
    }

    public static void SetCable(int cable) => Sh4DreamcastRuntime.Configuration.Cable = cable;
    public static void SetRollbackEnabled(bool enabled) => Sh4Configuration.RollbackEnabled = enabled;
    public static void BindContent(Func<(string Path, string GameId, string FileName)>? readContent) =>
        Sh4DreamcastRuntime.ReadContent = readContent;

    public static bool ReserveAddressSpace() => Memory.ExternalMemoryMap.ReserveAddressSpace();
    public static void ReleaseAddressSpace() => Memory.ExternalMemoryMap.ReleaseAddressSpace();
    public static void InitializeMappings() => Memory.ExternalMemoryMap.InitializeMappings();
    public static void InitializeMemory() => Memory.InitializeMemory();
    public static void ResetMemory(bool hard) => Memory.ResetMemory(hard);
    public static void TerminateMemory() => Memory.TerminateMemory();
    public static void MapDefaultMemory() => Memory.MapDefaultMemory();
    public static void SetMemoryHandlers() => Memory.SetMemoryHandlers();
    public static void ProtectWatchedMemory() => Memory.ExternalMemoryMap.ProtectWatchedMemory();
    public static void UnprotectWatchedMemory() => Memory.ExternalMemoryMap.UnprotectWatchedMemory();
    public static void ResetMemoryWatch() => Memory.ExternalMemoryMap.ResetMemoryWatch();

    public static void FlushMmuTable() => Memory.FlushMmuTable();
    public static void SetMmuState() => Memory.SetMmuState();
    public static void SerializeRegisters(BinaryWriter writer, bool rollback) => Memory.SerializeRegisters(writer, rollback);
    public static void DeserializeRegisters(BinaryReader reader, int version, bool rollback) =>
        Memory.DeserializeRegisters(reader, version, rollback);
    public static void SerializeTimerAndMmu(BinaryWriter writer) => Memory.SerializeTimerAndMmu(writer);
    public static void DeserializeTimerAndMmu(BinaryReader reader, int version) => Memory.DeserializeTimerAndMmu(reader, version);

    public static void ResetScheduler(bool hard) => Scheduler.Reset(hard);
    public static void InitializeAudioClock() => Sh4DreamcastAudioClock.Init();
    public static void ResetAudioClock(bool hard) => Sh4DreamcastAudioClock.Reset(hard);
    public static void TerminateAudioClock() => Sh4DreamcastAudioClock.Term();
    public static ulong GetClockCycles() => Scheduler.Now64();
    public static void RecomputeNextEvent() => Scheduler.RecomputeNext();

    public static void WriteDmaOperation(uint operation) => Sh4DreamcastRuntime.Dma.DmaOperation = operation;
    public static void WritePortAData(uint data) => Sh4DreamcastRuntime.BusState.PortAData = data;
    public static void WritePortAControl(uint control) => Sh4DreamcastRuntime.BusState.PortAControl = control;

    public static void SetUserDataDirectory(string directory) => Sh4Platform.SetUserDataDirectory(directory);
    public static string GetWritableDataPath(string name) => Sh4Platform.GetWritableDataPath(name);
    public static void TerminateDebugger() => Sh4DreamcastRuntime.Debugger.Terminate();
    public static void SetUpSerialPort() => Sh4SerialFifoPort.SetUpPtyPipe();
    public static bool IsInstructionException(Exception exception) => exception is Sh4InstructionException;
    public static nint InstallWindowsFaultHandler() => Sh4WindowsFaultHandler.InstallForEmbeddedMachine();
    public static void UninstallWindowsFaultHandler(nint handler) => Sh4WindowsFaultHandler.UninstallForEmbeddedMachine(handler);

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
