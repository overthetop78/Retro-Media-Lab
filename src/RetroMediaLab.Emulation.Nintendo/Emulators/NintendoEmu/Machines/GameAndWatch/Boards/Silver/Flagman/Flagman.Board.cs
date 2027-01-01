using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman;
/// <summary>Flagman FL-02 : règles, horloge, LCD et buzzer directement exécutés en C#.</summary>
/// <remarks>Aucune ROM ni SVG externe n'est chargé. La référence matérielle reste le SM5A intégré à l'appareil.</remarks>
internal sealed partial class FlagmanBoard : INintendoMachine
{
    private readonly FlagmanLcdDecoder _display;
    private readonly short[] _audio = new short[FlagmanConstants.SamplesPerFrame];
    internal FlagmanBoard()
    {
        _display = new FlagmanLcdDecoder(); var initialized = false;
        try { Reset(true); initialized = true; }
        finally { if (!initialized) _display.Dispose(); }
    }
    public int Width => FlagmanConstants.Width;
    public int Height => FlagmanConstants.Height;
    public int Pitch => Width * FlagmanConstants.BytesPerPixel;
    public EmulationPixelFormat PixelFormat => EmulationPixelFormat.Xrgb8888;
    public float AspectRatio => FlagmanConstants.AspectRatio;
    public double FramesPerSecond => FlagmanConstants.FrameRate;
    public int SampleRate => FlagmanConstants.SampleRate;
    public EmulationAudioChannelLayout AudioChannelLayout => EmulationAudioChannelLayout.Mono;
    public EmulationVideoStandard? Region => null;
    public ReadOnlyMemory<byte> Video => _display.Video;
    public ReadOnlyMemory<short> Audio => _audio;
    internal int ActiveSegments => _display.ActiveSegments;
    public void RunFrame()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_stopped) return;
        HandleButtons(); AdvanceClock(); _elapsedSamples += FlagmanConstants.SamplesPerFrame; AdvanceGame();
        for (var sample = 0; sample < _audio.Length; sample++)
        {
            _audio[sample] = NextSample();
        }
        RenderVideo();
    }
    public void SetInput(EmulationInputSnapshot snapshot)
    {
        _pad = snapshot.Controllers.Count > 0 ? snapshot.Controllers[0].Buttons & 15 : 0;
        _panel = snapshot.Controllers.Count > FlagmanConstants.OptionsGroup ? snapshot.Controllers[FlagmanConstants.OptionsGroup].Buttons & 15 : 0;
    }
    public void Reset(bool cold)
    {
        _mode = FlagmanMode.SettingClock; _score = _bestA = _bestB = _position = _target = _shownFlags = _bars = _phaseFrames = 0;
        _lives = FlagmanConstants.InitialLives; _gameB = _replayRound = _stopped = false;
        _clockSeconds = _clockFrames = _settingRepeat = _idleSeconds = 0;
        _pad = _panel = _previousPad = _previousPanel = 0;
        _elapsedSamples = _responseSamples = 0; _toneSamples = _tonePhase = _toneFrequency = 0;
        Array.Clear(_sequence); Array.Clear(_audio);
        _dirty = true; RenderVideo();
    }
    public void Stop()
    {
        if (_stopped) return;
        try { SavePersistentClock(); } finally { _stopped = true; }
    }
    public void SetOption(string key, string value) => throw new ArgumentOutOfRangeException(nameof(key));
    public void SetControllerPortDevice(int port, PeripheralCategory peripheral)
    {
        if (port is < 0 or >= FlagmanConstants.InputGroups || peripheral is not (PeripheralCategory.Joystick or PeripheralCategory.None))
            throw new ArgumentOutOfRangeException(nameof(port));
    }
    public void Dispose()
    {
        if (_disposed) return;
        try { Stop(); } finally { try { _display.Dispose(); } finally { _disposed = true; } }
    }
}
