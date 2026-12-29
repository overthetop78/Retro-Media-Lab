using System.Collections.Frozen;
using System.IO;
using System.Security.Cryptography;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Contracts;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using NativeModelCatalog = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Dictionaries.ModelCatalog;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Services;

/// <summary>Raccorde l'assemblage sélectionné au contrat de cœur RML, sans connaître ses puces.</summary>
/// <remarks>Chaque machine fournit ses formats et cadences. Le tampon audio vient du SDK ; le thread appartient à Common.</remarks>
internal sealed class EmulatorCore : IEmulatorCore
{
    private readonly NintendoEmuModelDefinition _definition;
    private INintendoMachine? _machine;
    private readonly IEmulationAudioBuffer _audio = EmulationSdk.CreateAudioBuffer();
    private long _sequence, _audioFrames, _audioSequence;
    private double _videoTime;
    private bool _disposed;

    internal EmulatorCore(string model) => _definition = NativeModelCatalog.Get(model);
    private INintendoMachine Machine => _machine ?? throw new InvalidOperationException();
    public string Emulator => NintendoEmuConstants.Id;
    public string CoreName => NintendoEmuConstants.Name;
    public string CoreVersion => NintendoEmuConstants.Version;
    public string CoreSha256 { get; } = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(typeof(EmulatorCore).Assembly.Location)));
    public bool SupportsSaveStates => _machine?.SupportsSaveStates == true;
    public bool SupportsPointerCapture => _machine?.SupportsPointerCapture ?? _definition.SupportsPointerCapture;
    public bool ShutdownRequested { get; private set; }
    public HostProcessState HostProcessState => HostProcessState.InProcess;
    public int? HostProcessId => null;
    public EmulationVideoStandard? Region => _machine?.Region;
    public long? ProcessorClockHz => _machine?.ProcessorClockHz;
    public int DiskCount => _machine?.DiskCount ?? 0;
    public int CurrentDiskIndex => _machine?.CurrentDiskIndex ?? -1;
    public int MinimumAudioLatencyMilliseconds => _machine?.MinimumAudioLatencyMilliseconds ?? 0;
    public int BufferedAudioFrames => _audio.BufferedFrames;
    public long AudioOverrunCount => _audio.OverrunCount;
    public long AudioUnderrunCount => _audio.UnderrunCount;
    public double FramesPerSecond => _machine?.FramesPerSecond ?? _definition.FramesPerSecond;
    public int SampleRate => _machine?.SampleRate ?? _definition.SampleRate;
    public VideoFrame? LatestVideoFrame { get; private set; }
    public AudioChunk? LatestAudioChunk { get; private set; }
    public IReadOnlyList<CoreOption> Options => _machine?.Options ?? [];
    public IReadOnlyList<string> Diagnostics => _machine?.Diagnostics ?? [];
    public IReadOnlyDictionary<int, bool> LedStates => _machine?.LedStates ?? FrozenDictionary<int, bool>.Empty;
    public IReadOnlySet<string> SupportedContentExtensions => _machine?.SupportedContentExtensions ?? FrozenSet<string>.Empty;

    public void Initialize(MachineConfiguration configuration, string sessionDirectory, string? saveDirectory = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_machine is not null) throw new InvalidOperationException();
        if (configuration.EmulatorId != NintendoEmuConstants.Id || configuration.Model != _definition.Model)
            throw new ArgumentOutOfRangeException(nameof(configuration));
        var machine = _definition.Create(configuration);
        var initialized = false;
        try
        {
            machine.ConfigurePersistentStorage(saveDirectory);
            _machine = machine;
            initialized = true;
        }
        finally { if (!initialized) machine.Dispose(); }
        _sequence = _audioFrames = _audioSequence = 0;
        _videoTime = 0;
        LatestVideoFrame = null;
        ShutdownRequested = false;
    }

    public void RunFrame()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var machine = Machine;
        if (ShutdownRequested) return;
        machine.RunFrame();
        _videoTime += 1d / machine.FramesPerSecond;
        // Les consommateurs App peuvent conserver une trame : ils ne reçoivent pas les tampons mutables du matériel.
        LatestVideoFrame = new(machine.Video.ToArray(), machine.Width, machine.Height, machine.Pitch,
            machine.PixelFormat, machine.AspectRatio, ++_sequence, TimeSpan.FromSeconds(_videoTime));
        if (!machine.Audio.IsEmpty)
        {
            var samples = machine.Audio.ToArray();
            var channels = System.Numerics.BitOperations.PopCount((uint)machine.AudioChannelLayout);
            var frames = samples.Length / channels;
            LatestAudioChunk = new(samples, machine.SampleRate, frames, ++_audioSequence,
                TimeSpan.FromSeconds((double)_audioFrames / machine.SampleRate), machine.AudioChannelLayout);
            _audioFrames += frames;
            _audio.Enqueue(LatestAudioChunk);
        }
        ShutdownRequested = machine.ShutdownRequested;
    }

    public void SetInput(EmulationInputSnapshot snapshot) => Machine.SetInput(snapshot);
    public void SoftReset() { Machine.Reset(false); ClearAudio(); }
    public void HardReset() { Machine.Reset(true); ClearAudio(); }
    public void Stop()
    {
        try { _machine?.Stop(); }
        finally
        {
            try { _machine?.Dispose(); }
            finally { _machine = null; ShutdownRequested = true; ClearAudio(); }
        }
    }
    public void SetOption(string key, string value) => Machine.SetOption(key, value);
    public bool TryDequeueAudio(out AudioChunk? chunk) => _audio.TryDequeueNative(out chunk);
    private void ClearAudio() => _audio.ClearNative(() => LatestAudioChunk = null);
    public void SetAudioBufferStatus(AudioOutputBufferStatus? status) => _machine?.SetAudioBufferStatus(status);
    public DiskStatus GetDiskStatus() => Machine.GetDiskStatus();
    public void InsertMedia(MediaConfiguration media) => Machine.InsertMedia(media);
    public void EjectMedia(EmulationMediaSlot slot) => Machine.EjectMedia(slot);
    public void SelectDisk(int index) => Machine.SelectDisk(index);
    public void SaveMediaChanges(EmulationMediaSlot slot) => Machine.SaveMediaChanges(slot);
    public bool HasUnsavedMediaChanges(EmulationMediaSlot slot) => Machine.HasUnsavedMediaChanges(slot);
    public byte[] SaveState() => Machine.SaveState();
    public void LoadState(ReadOnlySpan<byte> state) { Machine.LoadState(state); ClearAudio(); }
    public void SetControllerPortDevice(int port, PeripheralCategory peripheral) => Machine.SetControllerPortDevice(port, peripheral);
    public void Dispose()
    {
        if (_disposed) return;
        try { Stop(); }
        finally
        {
            try { _machine?.Dispose(); }
            finally { _machine = null; LatestVideoFrame = null; _disposed = true; }
        }
    }
}
