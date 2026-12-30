using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Common;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BombSweeper.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BombSweeper;

/// <summary>BD-62 : labyrinthes, parois poussables et bombes, deux dalles LCD, commandes, horloge et état propres à l'appareil.</summary>
internal sealed partial class BombSweeperBoard : INintendoMachine
{
    private readonly GameAndWatchLcdDisplay _display;
    private readonly short[] _audio = new short[BombSweeperConstants.SamplesPerFrame];

    internal BombSweeperBoard()
    {
        _display = new GameAndWatchLcdDisplay(BombSweeperLcdPaths.Paths, BombSweeperLcdPaths.Bindings,
            BombSweeperConstants.Width, BombSweeperConstants.Height,
            BombSweeperConstants.LcdNativeWidth, BombSweeperConstants.LcdNativeHeight, BombSweeperConstants.LcdBackground);
        var initialized = false;
        try { Reset(true); initialized = true; }
        finally { if (!initialized) _display.Dispose(); }
    }

    public int Width => BombSweeperConstants.Width;
    public int Height => BombSweeperConstants.Height;
    public int Pitch => Width * BombSweeperConstants.BytesPerPixel;
    public EmulationPixelFormat PixelFormat => EmulationPixelFormat.Xrgb8888;
    public float AspectRatio => (float)Width / Height;
    public double FramesPerSecond => BombSweeperConstants.FrameRate;
    public int SampleRate => BombSweeperConstants.SampleRate;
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
        _panel = snapshot.Controllers.Count > BombSweeperConstants.OptionsGroup
            ? snapshot.Controllers[BombSweeperConstants.OptionsGroup].Buttons & 31 : 0;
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
        if (port is < 0 or >= BombSweeperConstants.InputGroups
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
