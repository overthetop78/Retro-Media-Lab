using RetroMediaLab.Chips.CPU.Sharp.SM51x.SM512.Services;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BlackJack.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BlackJack;

/// <summary>BJ-60 : règles du blackjack et des combinaisons, deux dalles LCD, commandes, horloge et état propres à l'appareil.</summary>
internal sealed partial class BlackJackBoard : INintendoMachine, ISm51xPins
{
    private readonly GameAndWatchLcdDisplay _display;
    private readonly Sm512 _chip;
    private readonly short[] _audio = new short[BlackJackConstants.SamplesPerFrame];

    internal BlackJackBoard()
    {
        _display = new GameAndWatchLcdDisplay(BlackJackLcdPaths.Paths, BlackJackLcdPaths.Bindings,
            BlackJackConstants.OutputWidth, BlackJackConstants.OutputHeight, BlackJackConstants.LcdBackground);
        var initialized = false;
        try { _display.PrepareBackground("Inlay");_display.PrepareLcd(); _chip = new Sm512(BlackJackFixedProgram.Program, this); Reset(true); initialized = true; }
        finally { if (!initialized) _display.Dispose(); }
    }

    public int Width => BlackJackConstants.OutputWidth;
    public int Height => BlackJackConstants.OutputHeight;
    public int Pitch => Width * BlackJackConstants.BytesPerPixel;
    public EmulationPixelFormat PixelFormat => EmulationPixelFormat.Xrgb8888;
    public float AspectRatio => BlackJackConstants.OutputAspectRatio;
    public double FramesPerSecond => BlackJackConstants.FrameRate;
    public int SampleRate => BlackJackConstants.SampleRate;
    public EmulationAudioChannelLayout AudioChannelLayout => EmulationAudioChannelLayout.Mono;
    public EmulationVideoStandard? Region => null;
    public ReadOnlyMemory<byte> Video => _display.Video;
    public ReadOnlyMemory<short> Audio => _audio;

    public void RunFrame()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_stopped) return;
        HandleButtons();
        AdvanceGame();
        RenderVideo();
    }

    public void SetInput(EmulationInputSnapshot snapshot)
    {
        _pad = snapshot.Controllers.Count > 0 ? snapshot.Controllers[0].Buttons & 15 : 0;
        _panel = snapshot.Controllers.Count > BlackJackConstants.OptionsGroup
            ? snapshot.Controllers[BlackJackConstants.OptionsGroup].Buttons & 31 : 0;
    }

    public void Reset(bool cold)
    {
        _pad = _panel = _previousPanel = 0;
        ResetGame();
        _stopped = false;
        Array.Clear(_audio);
        RenderVideo();
    }

    public void Stop()
    {
        if (_stopped) return;
        try { SavePersistentClock(); }
        finally { _stopped = true; }
    }

    public void SetOption(string key, string value) => throw new ArgumentOutOfRangeException(nameof(key));

    public void SetControllerPortDevice(int port, PeripheralCategory peripheral)
    {
        if (port is < 0 or >= BlackJackConstants.InputGroups
            || peripheral is not (PeripheralCategory.Joystick or PeripheralCategory.None))
            throw new ArgumentOutOfRangeException(nameof(port));
    }

    public void Dispose()
    {
        if (_disposed) return;
        try { Stop(); }
        finally { try { _display.Dispose(); } finally { _disposed = true; } }
    }
}
