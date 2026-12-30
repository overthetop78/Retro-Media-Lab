using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Chef.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Chef.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.WideScreen.Chef;
/// <summary>Chef : règles, horloge, réveil, LCD et buzzer exécutés en C#.</summary>
internal sealed partial class ChefBoard : INintendoMachine
{
    private readonly GameAndWatchLcdDisplay _display;
    private readonly short[] _audio = new short[ChefConstants.SamplesPerFrame];
    internal ChefBoard()
    {
        _display = new GameAndWatchLcdDisplay(ChefLcdPaths.Paths, ChefLcdPaths.Bindings, ChefConstants.Width, ChefConstants.Height, ChefConstants.LcdNativeWidth, ChefConstants.LcdNativeHeight, ChefConstants.LcdBackground); var initialized = false;
        try { Reset(true); initialized = true; }
        finally { if (!initialized) _display.Dispose(); }
    }
    public int Width => ChefConstants.Width;
    public int Height => ChefConstants.Height;
    public int Pitch => Width * ChefConstants.BytesPerPixel;
    public EmulationPixelFormat PixelFormat => EmulationPixelFormat.Xrgb8888;
    public float AspectRatio => (float)Width / Height;
    public double FramesPerSecond => ChefConstants.FrameRate;
    public int SampleRate => ChefConstants.SampleRate;
    public EmulationAudioChannelLayout AudioChannelLayout => EmulationAudioChannelLayout.Mono;
    public EmulationVideoStandard? Region => null;
    public ReadOnlyMemory<byte> Video => _display.Video;
    public ReadOnlyMemory<short> Audio => _audio;
    public void RunFrame()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_stopped) return;
        HandleButtons(); AdvanceClock(); _elapsedSamples += ChefConstants.SamplesPerFrame; AdvanceGame();
        for (var sample = 0; sample < _audio.Length; sample++)
        {
            _audio[sample] = NextSample();
        }
        RenderVideo();
    }
    public void SetInput(EmulationInputSnapshot snapshot)
    {
        _pad = snapshot.Controllers.Count > 0 ? snapshot.Controllers[0].Buttons & 15 : 0;
        _panel = snapshot.Controllers.Count > ChefConstants.OptionsGroup ? snapshot.Controllers[ChefConstants.OptionsGroup].Buttons & 31 : 0;
    }
    public void Reset(bool cold)
    {
        ResetGame(); _mode = ChefMode.SettingClock;
        _score = _bestA = _bestB = _clockSeconds = _clockFrames = _settingRepeat = _idleSeconds = 0;
        _pad = _panel = _previousPad = _previousPanel = 0; _elapsedSamples = 0;
        _gameB = _stopped = _alarmEnabled = false; _alarmSeconds = _alarmFrames = 0; _toneSamples = _tonePhase = _toneFrequency = 0;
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
        if (port is < 0 or >= ChefConstants.InputGroups || peripheral is not (PeripheralCategory.Joystick or PeripheralCategory.None))
            throw new ArgumentOutOfRangeException(nameof(port));
    }
    public void Dispose()
    {
        if (_disposed) return;
        try { Stop(); } finally { try { _display.Dispose(); } finally { _disposed = true; } }
    }
}
