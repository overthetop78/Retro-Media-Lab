using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Vermin.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Vermin.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Vermin;
/// <summary>Vermin MT-03 : règles, horloge, LCD et buzzer directement exécutés en C#.</summary>
/// <remarks>Aucune ROM ni SVG externe n'est chargé. La référence matérielle reste le SM5A intégré à l'appareil.</remarks>
internal sealed partial class VerminBoard : INintendoMachine
{
    private readonly GameAndWatchLcdDisplay _display;
    private readonly short[] _audio = new short[VerminConstants.SamplesPerFrame];
    internal VerminBoard()
    {
        _display = new GameAndWatchLcdDisplay(VerminLcdPaths.Paths, VerminLcdPaths.Bindings, VerminConstants.Width, VerminConstants.Height, VerminLcdPaths.Width, VerminLcdPaths.Height, VerminLcdPaths.Background); var initialized = false;
        try { Reset(true); initialized = true; }
        finally { if (!initialized) _display.Dispose(); }
    }
    public int Width => VerminConstants.Width;
    public int Height => VerminConstants.Height;
    public int Pitch => Width * VerminConstants.BytesPerPixel;
    public EmulationPixelFormat PixelFormat => EmulationPixelFormat.Xrgb8888;
    public float AspectRatio => (float)Width / Height;
    public double FramesPerSecond => VerminConstants.FrameRate;
    public int SampleRate => VerminConstants.SampleRate;
    public EmulationAudioChannelLayout AudioChannelLayout => EmulationAudioChannelLayout.Mono;
    public EmulationVideoStandard? Region => null;
    public ReadOnlyMemory<byte> Video => _display.Video;
    public ReadOnlyMemory<short> Audio => _audio;
    public void RunFrame()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_stopped) return;
        HandleButtons(); AdvanceClock(); _elapsedSamples += VerminConstants.SamplesPerFrame; AdvanceGame();
        for (var sample = 0; sample < _audio.Length; sample++)
        {
            _audio[sample] = NextSample();
        }
        RenderVideo();
    }
    public void SetInput(EmulationInputSnapshot snapshot)
    {
        _pad = snapshot.Controllers.Count > 0 ? snapshot.Controllers[0].Buttons & 15 : 0;
        _panel = snapshot.Controllers.Count > VerminConstants.OptionsGroup ? snapshot.Controllers[VerminConstants.OptionsGroup].Buttons & 15 : 0;
    }
    public void Reset(bool cold)
    {
        ResetGame(); _mode = VerminMode.SettingClock;
        _score = _bestA = _bestB = _clockSeconds = _clockFrames = _settingRepeat = _idleSeconds = 0;
        _pad = _panel = _previousPad = _previousPanel = 0; _elapsedSamples = 0;
        _gameB = _stopped = false; _toneSamples = _tonePhase = _toneFrequency = 0;
        _dirty = true; Array.Clear(_audio); RenderVideo();
    }
    public void Stop()
    {
        if (_stopped) return;
        try { SavePersistentClock(); } finally { _stopped = true; }
    }
    public void SetOption(string key, string value) => throw new ArgumentOutOfRangeException(nameof(key));
    public void SetControllerPortDevice(int port, PeripheralCategory peripheral)
    {
        if (port is < 0 or >= VerminConstants.InputGroups || peripheral is not (PeripheralCategory.Joystick or PeripheralCategory.None))
            throw new ArgumentOutOfRangeException(nameof(port));
    }
    public void Dispose()
    {
        if (_disposed) return;
        try { Stop(); } finally { try { _display.Dispose(); } finally { _disposed = true; } }
    }
}
