using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKongII.Constants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKongII.Enums;
namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.DonkeyKongII;
/// <summary>DonkeyKongII : jeu, deux LCD verticaux, horloge, réveil et buzzer exécutés en C#.</summary>
internal sealed partial class DonkeyKongIIBoard : INintendoMachine
{
    private readonly GameAndWatchLcdDisplay _display;
    private readonly short[] _audio = new short[DonkeyKongIIConstants.SamplesPerFrame];
    internal DonkeyKongIIBoard()
    {
        _display = new GameAndWatchLcdDisplay(DonkeyKongIILcdPaths.Paths, DonkeyKongIILcdPaths.Bindings, DonkeyKongIIConstants.OutputWidth, DonkeyKongIIConstants.OutputHeight, DonkeyKongIIConstants.LcdBackground); var initialized = false;
        try { _display.PrepareBackground("Inlay"); Reset(true); initialized = true; }
        finally { if (!initialized) _display.Dispose(); }
    }
    public int Width => DonkeyKongIIConstants.OutputWidth;
    public int Height => DonkeyKongIIConstants.OutputHeight;
    public int Pitch => Width * DonkeyKongIIConstants.BytesPerPixel;
    public EmulationPixelFormat PixelFormat => EmulationPixelFormat.Xrgb8888;
    public float AspectRatio => DonkeyKongIIConstants.OutputAspectRatio;
    public double FramesPerSecond => DonkeyKongIIConstants.FrameRate;
    public int SampleRate => DonkeyKongIIConstants.SampleRate;
    public EmulationAudioChannelLayout AudioChannelLayout => EmulationAudioChannelLayout.Mono;
    public EmulationVideoStandard? Region => null;
    public ReadOnlyMemory<byte> Video => _display.Video;
    public ReadOnlyMemory<short> Audio => _audio;
    public void RunFrame()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_stopped) return;
        HandleButtons(); AdvanceClock(); _elapsedSamples += DonkeyKongIIConstants.SamplesPerFrame; AdvanceGame();
        for (var sample = 0; sample < _audio.Length; sample++)
        {
            _audio[sample] = NextSample();
        }
        RenderVideo();
    }
    public void SetInput(EmulationInputSnapshot snapshot)
    {
        _pad = snapshot.Controllers.Count > 0 ? snapshot.Controllers[0].Buttons & 31 : 0;
        _panel = snapshot.Controllers.Count > DonkeyKongIIConstants.OptionsGroup ? snapshot.Controllers[DonkeyKongIIConstants.OptionsGroup].Buttons & 31 : 0;
    }
    public void Reset(bool cold)
    {
        ResetGame(); _mode = DonkeyKongIIMode.SettingClock;
        _score = _bestA = _bestB = _clockSeconds = _clockFrames = _settingRepeat = 0;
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
        if (port is < 0 or >= DonkeyKongIIConstants.InputGroups || peripheral is not (PeripheralCategory.Joystick or PeripheralCategory.None))
            throw new ArgumentOutOfRangeException(nameof(port));
    }
    public void Dispose()
    {
        if (_disposed) return;
        try { Stop(); } finally { try { _display.Dispose(); } finally { _disposed = true; } }
    }
}
