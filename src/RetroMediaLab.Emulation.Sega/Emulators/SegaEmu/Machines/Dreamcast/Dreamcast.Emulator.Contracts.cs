using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal enum DreamcastEvent
{
    Start,
    Pause,
    Resume,
    Terminate,
    LoadState,
    VBlank,
    Network,
    DiscChange,
    LocaleChange,
    Max = LocaleChange
}

internal sealed partial class DreamcastEvents
{
    internal delegate void Callback(DreamcastEvent kind, nint argument);

    private static readonly DreamcastEvents Instance = new();
    private readonly List<(Callback Callback, nint Argument)>[] _callbacks = new List<(Callback, nint)>[(int)DreamcastEvent.Max + 1];

    private DreamcastEvents()
    {
        for (int i = 0; i < _callbacks.Length; i++)
            _callbacks[i] = [];
    }

    internal static void Listen(DreamcastEvent kind, Callback callback, nint argument = 0) =>
        Instance.Register(kind, callback, argument);

    internal static void Unlisten(DreamcastEvent kind, Callback callback, nint argument = 0) =>
        Instance.Unregister(kind, callback, argument);

    internal static void Broadcast(DreamcastEvent kind) => Instance.BroadcastInternal(kind);

    private partial void Register(DreamcastEvent kind, Callback callback, nint argument);
    private partial void Unregister(DreamcastEvent kind, Callback callback, nint argument);
    private partial void BroadcastInternal(DreamcastEvent kind);
}

internal sealed class DreamcastLoadProgress
{
    private bool _cancelled;
    private string? _label;
    private float _progress;

    internal bool Cancelled
    {
        get => Volatile.Read(ref _cancelled);
        set => Volatile.Write(ref _cancelled, value);
    }

    internal string? Label
    {
        get => Volatile.Read(ref _label);
        set => Volatile.Write(ref _label, value);
    }

    internal float Progress
    {
        get => Volatile.Read(ref _progress);
        set => Volatile.Write(ref _progress, value);
    }

    internal void Reset()
    {
        Cancelled = false;
        Label = null;
        Progress = 0;
    }
}

internal sealed partial class DreamcastEmulator
{
    private enum State
    {
        Uninitialized = 0,
        Init,
        Loaded,
        Running,
        Error,
        Terminated
    }

    private volatile State _state = State.Uninitialized;
    private DreamcastExecutionWorker? _continuousProducer;
    private long _continuousGeneration;
    private bool _resetRequested;
    private bool _singleStep;
    private ulong _startTime;
    private uint _stepRangeFrom;
    private uint _stepRangeTo;
    private bool _stopRequested;
    private readonly object _mutex = new();
    private Sh4Execution? _interpreter;
    private Sh4Execution? _recompiler;
    private readonly DreamcastThreadRunner _runner = new();

    internal partial void Init();
    internal partial void Term();
    internal partial void LoadGame(string? path, DreamcastLoadProgress? progress = null);
    internal partial void UnloadGame();
    internal partial void Run();
    internal partial void Start();
    internal partial void Stop();
    internal partial void Step();
    internal partial void StepRange(uint from, uint to);
    internal partial bool Render();
    internal partial void SetNetworkState(bool online);
    internal partial void RequestReset();
    internal partial void VBlank();
    internal partial bool RestartCpu();
    internal partial void LoadState(DreamcastStateDeserializer reader);
    internal partial void InsertGdRom(string path);
    internal partial void OpenGdRom();
    internal partial Sh4Execution GetSh4Executor();
    internal partial void Reset(bool hard);
    private partial bool CheckStatus(bool wait = false);
    private partial void RunInternal();
    private static partial void DiscChange();
    internal static partial void LoadGameSpecificSettings();
    internal static partial Sh4PlatformSystem GetGamePlatform(string filename);

    internal bool Running => _state == State.Running;

    internal void Run(Action action) => _runner.RunOnThread(action);
}

internal static class DreamcastHost
{
    internal static Action? RequestShutdown { get; set; }
    internal static IDreamcastArcadeDevices? ArcadeDevices { get; set; }
    internal static Func<string, bool>? ResetCheats { get; set; }
    internal static Action? BeginNetworkHandshake { get; set; }
    internal static Action? EndNetworkHandshake { get; set; }
    internal static Action? EndNetworkSession { get; set; }

    internal static IDreamcastArcadeDevices RequireArcadeDevices() =>
        ArcadeDevices ?? throw new NotSupportedException("Dreamcast arcade hardware is unavailable.");

    internal static void Exit()
    {
        DreamcastEmulator.Instance.GetSh4Executor().Stop();
        RequestShutdown?.Invoke();
    }
}

internal unsafe interface IDreamcastArcadeDevices
{
    Sh4PlatformSystem GetPlatform(string filename);
    void LoadRom(string path, string filename, DreamcastLoadProgress? progress);
    void LoadBios(string? path);
    void ConfigureEeprom();
    bool NetworkSupported { get; }
    IDreamcastArcadeCartridge? Cartridge { get; }
    void SerializeSystemPeripherals(BinaryWriter writer);
    void DeserializeSystemPeripherals(BinaryReader reader, int version);
    void SerializeCartridge(BinaryWriter writer);
    void DeserializeCartridge(BinaryReader reader, int version);
}

internal unsafe interface IDreamcastArcadeCartridge
{
    byte* GetPointer(uint address, ref uint length);
}

internal static partial class DreamcastStateFiles
{
    internal static partial void Save(int index = 0, ReadOnlySpan<byte> pngData = default);
    internal static partial void Load(int index = 0);
    internal static partial long GetCreationDate(int index);
    internal static partial void GetScreenshot(int index, List<byte> pngData);
    internal static partial bool CanSave();
}

internal sealed class DreamcastException(string message) : Exception(message);
