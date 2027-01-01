using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.GreenHouse.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.GreenHouse.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.GreenHouse;
/// <summary>GreenHouse : jeu, deux LCD verticaux, horloge, réveil et buzzer exécutés en C#.</summary>
internal sealed partial class GreenHouseBoard : INintendoMachine
{
    private readonly GameAndWatchLcdDisplay _display;
    private readonly short[] _audio = new short[GreenHouseConstants.SamplesPerFrame];
    internal GreenHouseBoard()
    {
        _display = new GameAndWatchLcdDisplay(GreenHouseLcdPaths.Paths, GreenHouseLcdPaths.Bindings, GreenHouseConstants.OutputWidth, GreenHouseConstants.OutputHeight, GreenHouseConstants.LcdBackground); var initialized = false;
        try { _display.PrepareBackground("Inlay"); Reset(true); initialized = true; }
        finally { if (!initialized) _display.Dispose(); }
    }
    public int Width => GreenHouseConstants.OutputWidth;
    public int Height => GreenHouseConstants.OutputHeight;
    public int Pitch => Width * GreenHouseConstants.BytesPerPixel;
    public EmulationPixelFormat PixelFormat => EmulationPixelFormat.Xrgb8888;
    public float AspectRatio => GreenHouseConstants.OutputAspectRatio;
    public double FramesPerSecond => GreenHouseConstants.FrameRate;
    public int SampleRate => GreenHouseConstants.SampleRate;
    public EmulationAudioChannelLayout AudioChannelLayout => EmulationAudioChannelLayout.Mono;
    public EmulationVideoStandard? Region => null;
    public ReadOnlyMemory<byte> Video => _display.Video;
    public ReadOnlyMemory<short> Audio => _audio;
    public void RunFrame()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_stopped) return;
        HandleButtons(); AdvanceClock(); _elapsedSamples += GreenHouseConstants.SamplesPerFrame; AdvanceGame();
        for (var sample = 0; sample < _audio.Length; sample++)
        {
            _audio[sample] = NextSample();
        }
        RenderVideo();
    }
    public void SetInput(EmulationInputSnapshot snapshot)
    {
        _pad = snapshot.Controllers.Count > 0 ? snapshot.Controllers[0].Buttons & 31 : 0;
        _panel = snapshot.Controllers.Count > GreenHouseConstants.OptionsGroup ? snapshot.Controllers[GreenHouseConstants.OptionsGroup].Buttons & 31 : 0;
    }
    public void Reset(bool cold)
    {
        ResetGame(); _mode = GreenHouseMode.SettingClock;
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
        if (port is < 0 or >= GreenHouseConstants.InputGroups || peripheral is not (PeripheralCategory.Joystick or PeripheralCategory.None))
            throw new ArgumentOutOfRangeException(nameof(port));
    }
    public void Dispose()
    {
        if (_disposed) return;
        try { Stop(); } finally { try { _display.Dispose(); } finally { _disposed = true; } }
    }
}
