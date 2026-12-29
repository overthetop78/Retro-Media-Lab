using System.Collections.Frozen;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;

/// <summary>Contrat entre le cœur NintendoEmu et l'assemblage matériel sélectionné.</summary>
/// <remarks>Chaque machine fournit ses formats, sa cadence et ses commandes. Le cœur ne connaît aucune puce particulière.</remarks>
internal interface INintendoMachine : IDisposable
{
    int Width { get; }
    int Height { get; }
    int Pitch { get; }
    EmulationPixelFormat PixelFormat { get; }
    float AspectRatio { get; }
    double FramesPerSecond { get; }
    int SampleRate { get; }
    EmulationAudioChannelLayout AudioChannelLayout { get; }
    EmulationVideoStandard? Region { get; }
    ReadOnlyMemory<byte> Video { get; }
    ReadOnlyMemory<short> Audio { get; }
    long? ProcessorClockHz => null;
    bool SupportsPointerCapture => false;
    bool SupportsSaveStates => false;
    bool ShutdownRequested => false;
    int DiskCount => 0;
    int CurrentDiskIndex => -1;
    int MinimumAudioLatencyMilliseconds => 0;
    IReadOnlyList<CoreOption> Options => [];
    IReadOnlyList<string> Diagnostics => [];
    IReadOnlyDictionary<int, bool> LedStates => FrozenDictionary<int, bool>.Empty;
    IReadOnlySet<string> SupportedContentExtensions => FrozenSet<string>.Empty;
    void ConfigurePersistentStorage(string? directory) { }
    void RunFrame();
    void SetInput(EmulationInputSnapshot snapshot);
    void SetOption(string key, string value);
    void Reset(bool cold);
    void Stop();
    void SetControllerPortDevice(int port, PeripheralCategory peripheral);
    void SetAudioBufferStatus(AudioOutputBufferStatus? status) { }
    DiskStatus GetDiskStatus() => new(0, -1, true, []);
    void InsertMedia(MediaConfiguration media) => throw new NotSupportedException();
    void EjectMedia(EmulationMediaSlot slot) => throw new NotSupportedException();
    void SelectDisk(int index) => throw new NotSupportedException();
    void SaveMediaChanges(EmulationMediaSlot slot) => throw new NotSupportedException();
    bool HasUnsavedMediaChanges(EmulationMediaSlot slot) => false;
    byte[] SaveState() => throw new NotSupportedException();
    void LoadState(ReadOnlySpan<byte> state) => throw new NotSupportedException();
}
